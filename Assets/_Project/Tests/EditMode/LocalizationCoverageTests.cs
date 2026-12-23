using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class LocalizationCoverageTests
	{
		private static readonly string[] Locales = { "en", "uk", "ru" };

		private static string ProjectRoot
		{
			get { return Path.Combine(UnityEngine.Application.dataPath, "_Project"); }
		}

		private static string GameDataRoot
		{
			get { return Path.Combine(ProjectRoot, "Content", "GameData"); }
		}

		[Test]
		public void Tables_EveryKeyHasTextAndMatchingPlaceholdersInAllLocales()
		{
			List<string> problems = new List<string>();

			foreach (CatalogTable table in LoadTables())
			{
				foreach (CatalogRow row in table.Rows)
				{
					string key = row.GetString("key");
					string expected = GetPlaceholders(row.GetOptionalString("en"));

					foreach (string locale in Locales)
					{
						string text = row.GetOptionalString(locale);

						if (string.IsNullOrWhiteSpace(text))
						{
							problems.Add(table.Name + " " + key + ": empty " + locale);
						}
						else if (GetPlaceholders(text) != expected)
						{
							problems.Add(table.Name + " " + key + ": placeholders differ in " + locale);
						}
					}
				}
			}

			CollectionAssert.IsEmpty(problems);
		}

		[Test]
		public void Tables_ShareNoKeys()
		{
			HashSet<string> keys = new HashSet<string>();
			List<string> repeated = new List<string>();

			foreach (CatalogTable table in LoadTables())
			{
				foreach (CatalogRow row in table.Rows)
				{
					string key = row.GetString("key");

					if (!keys.Add(key))
					{
						repeated.Add(key);
					}
				}
			}

			CollectionAssert.IsEmpty(repeated, "A key must have one source table");
		}

		[Test]
		public void Catalogs_EveryKeyColumnReferencesAnExistingText()
		{
			HashSet<string> keys = LoadKeys();
			List<string> missing = new List<string>();
			int references = 0;

			foreach (string path in Directory.GetFiles(GameDataRoot, "*.csv", SearchOption.AllDirectories))
			{
				string text = File.ReadAllText(path);
				string[] columns = text.Split('\n')[0].Trim('\uFEFF', '\r').Split(',');
				CatalogTable table = CatalogTable.Parse(Path.GetFileName(path), text);

				foreach (string column in columns)
				{
					if (!column.EndsWith("Key", System.StringComparison.Ordinal))
					{
						continue;
					}

					foreach (CatalogRow row in table.Rows)
					{
						string key = row.GetOptionalString(column);

						if (string.IsNullOrEmpty(key))
						{
							continue;
						}

						references++;

						if (!keys.Contains(key))
						{
							missing.Add(path.Substring(GameDataRoot.Length + 1) + ":" + row.Line + " " + column + " " + key);
						}
					}
				}
			}

			Assert.Greater(references, 0);
			CollectionAssert.IsEmpty(missing);
		}

		[Test]
		public void RuntimeCode_EveryLiteralLookupReferencesAnExistingText()
		{
			HashSet<string> keys = LoadKeys();
			List<string> missing = new List<string>();
			Regex lookup = new Regex("ocalization\\s*\\.(?:Get|TryGet)\\(\\s*\"([^\"]+)\"\\s*([,)])");
			int references = 0;

			foreach (string path in Directory.GetFiles(Path.Combine(ProjectRoot, "Runtime"), "*.cs", SearchOption.AllDirectories))
			{
				foreach (Match match in lookup.Matches(File.ReadAllText(path)))
				{
					references++;

					if (!keys.Contains(match.Groups[1].Value))
					{
						missing.Add(Path.GetFileName(path) + " " + match.Groups[1].Value);
					}
				}
			}

			Assert.Greater(references, 0);
			CollectionAssert.IsEmpty(missing);
		}

		[Test]
		public void RuntimeCode_ContainsNoCyrillicText()
		{
			List<string> files = new List<string>();
			Regex cyrillic = new Regex("[\\u0400-\\u04FF]");

			foreach (string path in Directory.GetFiles(Path.Combine(ProjectRoot, "Runtime"), "*.cs", SearchOption.AllDirectories))
			{
				if (cyrillic.IsMatch(File.ReadAllText(path)))
				{
					files.Add(Path.GetFileName(path));
				}
			}

			CollectionAssert.IsEmpty(files, "Player text belongs in the localization tables");
		}

		private static HashSet<string> LoadKeys()
		{
			HashSet<string> keys = new HashSet<string>();

			foreach (CatalogTable table in LoadTables())
			{
				foreach (CatalogRow row in table.Rows)
				{
					keys.Add(row.GetString("key"));
				}
			}

			return keys;
		}

		private static CatalogTable[] LoadTables()
		{
			return new[]
			{
				LoadTable("UIStrings", Path.Combine(ProjectRoot, "Localization", "UIStrings.csv")),
				LoadTable("Strings", Path.Combine(GameDataRoot, "Localization", "Strings.csv"))
			};
		}

		private static CatalogTable LoadTable(string name, string path)
		{
			return CatalogTable.Parse(name, File.ReadAllText(path), "key", "en", "uk", "ru");
		}

		private static string GetPlaceholders(string text)
		{
			SortedSet<string> indexes = new SortedSet<string>();

			foreach (Match match in Regex.Matches(text ?? string.Empty, @"\{(\d+)[^}]*\}"))
			{
				indexes.Add(match.Groups[1].Value);
			}

			return string.Join(",", indexes);
		}
	}
}
