using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace CareerXP.Editor.Content
{
	public static class ContentValidationCommand
	{
		public const string ReportPath = "Logs/ContentValidation.txt";
		public const string PythonValidatorPath = "Tools/validate_gamedata.py";

		private const int PythonTimeoutMilliseconds = 60000;

		private static readonly Regex PythonIssue = new Regex(@"^(?<path>[^:]+):(?<line>\d+): (?<message>.+)$");

		[MenuItem("Career XP/Content/Import and Validate")]
		public static void ImportAndValidate()
		{
			IReadOnlyList<ContentIssue> issues = Run(true);

			if (issues.Count == 0)
			{
				Debug.Log("Content validation passed.");
			}
		}

		public static IReadOnlyList<ContentIssue> Run(bool sync)
		{
			if (sync)
			{
				GameDataAddressables.Sync();
			}

			List<ContentIssue> issues = new List<ContentIssue>(ContentValidator.Validate(GameDataAddressables.Root));

			HashSet<string> reported = new HashSet<string>();

			foreach (ContentIssue issue in issues)
			{
				reported.Add(issue.Path + ":" + issue.Line);
			}

			foreach (ContentIssue issue in RunPythonValidator())
			{
				if (issue.Line == 0 || reported.Add(issue.Path + ":" + issue.Line))
				{
					issues.Add(issue);
				}
			}
			WriteReport(issues);

			foreach (ContentIssue issue in issues)
			{
				Debug.LogError(issue.ToString());
			}

			return issues;
		}

		public static string Describe(IReadOnlyList<ContentIssue> issues)
		{
			StringBuilder builder = new StringBuilder();

			builder.Append("Content validation failed with ").Append(issues.Count).Append(" issue(s).");

			foreach (ContentIssue issue in issues)
			{
				builder.AppendLine().Append(issue);
			}

			return builder.ToString();
		}

		private static void WriteReport(IReadOnlyList<ContentIssue> issues)
		{
			string directory = Path.GetDirectoryName(ReportPath);

			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}

			File.WriteAllText(ReportPath, issues.Count == 0 ? "Content validation passed." + Environment.NewLine : Describe(issues) + Environment.NewLine);
		}

		private static IEnumerable<ContentIssue> RunPythonValidator()
		{
			List<ContentIssue> issues = new List<ContentIssue>();

			if (!File.Exists(PythonValidatorPath))
			{
				issues.Add(new ContentIssue(PythonValidatorPath, 0, "validator script is missing"));

				return issues;
			}

			ProcessStartInfo info = new ProcessStartInfo("python", "-I \"" + PythonValidatorPath + "\"")
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			};

			try
			{
				using (Process process = Process.Start(info))
				{
					Task<string> errors = process.StandardError.ReadToEndAsync();

					process.StandardOutput.ReadToEnd();

					if (!process.WaitForExit(PythonTimeoutMilliseconds))
					{
						process.Kill();
						issues.Add(new ContentIssue(PythonValidatorPath, 0, "validator timed out"));

						return issues;
					}

					if (process.ExitCode != 0)
					{
						issues.AddRange(ParsePythonIssues(errors.Result));
					}
				}
			}
			catch (System.ComponentModel.Win32Exception)
			{
				Debug.LogWarning("python was not found; the extended GameData validation was skipped.");
			}

			return issues;
		}

		public static IReadOnlyList<ContentIssue> ParsePythonIssues(string text)
		{
			List<ContentIssue> issues = new List<ContentIssue>();

			foreach (string raw in text.Split('\n'))
			{
				string line = raw.Trim();

				if (line.Length == 0 || line.StartsWith("GameData validation failed", StringComparison.Ordinal))
				{
					continue;
				}

				Match match = PythonIssue.Match(line);

				if (match.Success)
				{
					issues.Add(new ContentIssue(match.Groups["path"].Value, int.Parse(match.Groups["line"].Value), match.Groups["message"].Value));
				}
				else
				{
					issues.Add(new ContentIssue(PythonValidatorPath, 0, line));
				}
			}

			return issues;
		}
	}
}
