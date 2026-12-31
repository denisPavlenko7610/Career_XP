using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SessionStyleSheetTests
	{
		private const string RootPrefix = ".shell-root ";

		private static readonly string[] SceneArtSheets = { "Room.uss", "RoomEras.uss" };

		[Test]
		public void SessionStyles_SelectorProperties_AreDeclaredOnce()
		{
			HashSet<string> declared = new HashSet<string>();
			List<string> repeated = new List<string>();

			foreach (string path in GetSheetPaths())
			{
				foreach (KeyValuePair<string, string> declaration in ReadDeclarations(path))
				{
					string selector = declaration.Key;

					if (selector.StartsWith(RootPrefix))
					{
						selector = selector.Substring(RootPrefix.Length);
					}

					string property = declaration.Value.Substring(0, declaration.Value.IndexOf(':')).Trim();

					if (!declared.Add(selector + " | " + property))
					{
						repeated.Add(Path.GetFileName(path) + ": " + selector + " repeats " + property);
					}
				}
			}

			Assert.Greater(declared.Count, 1000, "The session style sheets must be found");
			CollectionAssert.IsEmpty(repeated);
		}

		[Test]
		public void SessionStyles_Variables_AreDefined()
		{
			HashSet<string> defined = new HashSet<string>();
			HashSet<string> used = new HashSet<string>();

			foreach (string path in GetSheetPaths())
			{
				string text = File.ReadAllText(path);

				foreach (Match match in Regex.Matches(text, @"^\s*(--[\w-]+)\s*:", RegexOptions.Multiline))
				{
					defined.Add(match.Groups[1].Value);
				}

				foreach (Match match in Regex.Matches(text, @"var\((--[\w-]+)"))
				{
					used.Add(match.Groups[1].Value);
				}
			}

			Assert.Greater(used.Count, 20, "The session style sheets must use theme variables");
			used.ExceptWith(defined);
			CollectionAssert.IsEmpty(used);
		}

		[Test]
		public void SessionStyles_ColorLiterals_StayInThemeAndSceneArt()
		{
			List<string> literals = new List<string>();

			foreach (string path in GetSheetPaths())
			{
				string name = Path.GetFileName(path);

				if (path.Contains("/Theme/") && name != "SharedStyles.uss" || System.Array.IndexOf(SceneArtSheets, name) >= 0)
				{
					continue;
				}

				foreach (KeyValuePair<string, string> declaration in ReadDeclarations(path))
				{
					if (Regex.IsMatch(declaration.Value, @"rgba?\(|:\s*#[0-9a-fA-F]{3,8}"))
					{
						literals.Add(name + ": " + declaration.Key + " " + declaration.Value);
					}
				}
			}

			CollectionAssert.IsEmpty(literals);
		}

		private static List<string> GetSheetPaths()
		{
			string projectRoot = Path.GetDirectoryName(UnityEngine.Application.dataPath);
			string shell = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Project/UI/Screens/SessionShell.uxml"));
			List<string> paths = new List<string>();

			foreach (Match match in Regex.Matches(shell, @"project://database/(Assets/_Project/UI/[^'""?]+\.uss)"))
			{
				paths.Add(projectRoot.Replace('\\', '/') + "/" + match.Groups[1].Value);
			}

			return paths;
		}

		private static List<KeyValuePair<string, string>> ReadDeclarations(string path)
		{
			string text = Regex.Replace(File.ReadAllText(path), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
			List<KeyValuePair<string, string>> declarations = new List<KeyValuePair<string, string>>();

			foreach (Match rule in Regex.Matches(text, @"([^{}]+)\{([^}]*)\}"))
			{
				foreach (string selector in rule.Groups[1].Value.Split(','))
				{
					string normalized = Regex.Replace(selector.Trim(), @"\s+", " ");

					foreach (Match declaration in Regex.Matches(rule.Groups[2].Value, @"[\w-]+\s*:[^;]+"))
					{
						declarations.Add(new KeyValuePair<string, string>(normalized, declaration.Value.Trim()));
					}
				}
			}

			return declarations;
		}
	}
}
