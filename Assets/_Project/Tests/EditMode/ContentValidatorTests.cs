using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Editor.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ContentValidatorTests
	{
		private sealed class PythonResult
		{
			public readonly int ExitCode;
			public readonly string StandardOutput;
			public readonly string StandardError;

			public PythonResult(int exitCode, string standardOutput, string standardError)
			{
				ExitCode = exitCode;
				StandardOutput = standardOutput;
				StandardError = standardError;
			}
		}

		private string _root;

		private static string RealRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		[SetUp]
		public void CopyGameData()
		{
			_root = Path.Combine(Path.GetTempPath(), "careerxp-content-" + Guid.NewGuid().ToString("N"));

			foreach (string file in Directory.GetFiles(RealRoot, "*", SearchOption.AllDirectories))
			{
				if (file.EndsWith(".meta", StringComparison.Ordinal))
				{
					continue;
				}

				string target = Path.Combine(_root, file.Substring(RealRoot.Length).TrimStart('\\', '/'));

				Directory.CreateDirectory(Path.GetDirectoryName(target));
				File.Copy(file, target);
			}
		}

		[TearDown]
		public void DeleteCopy()
		{
			Directory.Delete(_root, true);
		}

		private void Replace(string relative, string find, string replace)
		{
			string path = Path.Combine(_root, relative);
			string text = File.ReadAllText(path, Encoding.UTF8);

			Assert.IsTrue(text.Contains(find), find);
			File.WriteAllText(path, text.Replace(find, replace), new UTF8Encoding(false));
		}

		private PythonResult RunPythonValidator()
		{
			string scriptPath = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData", "validate_gamedata.py"));
			ProcessStartInfo startInfo = new ProcessStartInfo("python", "-I \"" + scriptPath + "\" \"" + _root + "\"")
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			};

			using (Process process = Process.Start(startInfo))
			{
				Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
				Task<string> standardError = process.StandardError.ReadToEndAsync();

				if (!process.WaitForExit(60000))
				{
					process.Kill();
					Assert.Fail("GameData validation script timed out.");
				}

				return new PythonResult(process.ExitCode, standardOutput.Result, standardError.Result);
			}
		}

		private void AssertPythonValidationFails(string expectedIssue)
		{
			PythonResult result = RunPythonValidator();
			string output = result.StandardOutput + result.StandardError;

			Assert.AreEqual(1, result.ExitCode, output);
			StringAssert.Contains(expectedIssue, output);
		}

		private static string Join(IReadOnlyList<ContentIssue> issues)
		{
			List<string> lines = new List<string>();

			foreach (ContentIssue issue in issues)
			{
				lines.Add(issue.ToString());
			}

			return string.Join("\n", lines);
		}

		[Test]
		public void Validate_RealGameData_HasNoIssues()
		{
			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(RealRoot);

			Assert.IsEmpty(issues, Join(issues));
		}

		[Test]
		public void PythonValidator_ValidGameData_Passes()
		{
			PythonResult result = RunPythonValidator();

			Assert.AreEqual(0, result.ExitCode, result.StandardError);
			StringAssert.StartsWith("OK:", result.StandardOutput);
		}

		[Test]
		[TestCase("")]
		[TestCase(" ")]
		public void PythonValidator_BlankTranslation_ReportsKeyAndLanguage(string translation)
		{
			Replace(
				"Localization/Strings.csv",
				"classic.action.report_project_risk.name,Report project risk accurately,Точно повідомити про ризик проєкту,",
				"classic.action.report_project_risk.name,Report project risk accurately," + translation + ",");

			PythonResult result = RunPythonValidator();
			string output = result.StandardOutput + result.StandardError;

			Assert.AreEqual(1, result.ExitCode, output);
			StringAssert.Contains("classic.action.report_project_risk.name", output);
			StringAssert.Contains("'uk'", output);
			StringAssert.Contains("empty", output);
		}

		[Test]
		public void PythonValidator_PlaceholderMismatch_ReportsKeyAndLanguage()
		{
			Replace("Localization/Strings.csv", "ui.day,Day {day},День {day},", "ui.day,Day {day},День,");

			AssertPythonValidationFails("('ui.day', 'uk', 'placeholder mismatch')");
		}

		[Test]
		public void PythonValidator_LanguageCatalogMismatch_IsRejected()
		{
			Replace("Localization/Languages.csv", "en,English,,starter_full", "xx,English,,starter_full");

			PythonResult result = RunPythonValidator();

			Assert.AreEqual(1, result.ExitCode, result.StandardOutput + result.StandardError);
		}

		[Test]
		public void PythonValidator_DuplicateIdentifier_IsReported()
		{
			Replace("Catalogs/Classic/Food.csv", "classic.food.2,classic.food.2.name", "classic.food.1,classic.food.2.name");

			AssertPythonValidationFails("('Catalogs/Classic/Food.csv', 'classic.food.1', 'duplicate id')");
		}

		[Test]
		public void PythonValidator_UnknownLocalizationKey_IsReported()
		{
			Replace("Catalogs/Classic/Food.csv", "classic.food.1,classic.food.1.name", "classic.food.1,classic.food.unknown.name");

			AssertPythonValidationFails("('Catalogs/Classic/Food.csv', 'nameKey', 'classic.food.unknown.name', 'missing localization')");
		}

		[Test]
		public void PythonValidator_UnknownForeignKey_IsReported()
		{
			Replace("Catalogs/Classic/Gigs.csv", "classic.rank.01,10,,false", "classic.rank.99,10,,false");

			AssertPythonValidationFails("('Catalogs/Classic/Gigs.csv', 'requiredRankId', 'classic.rank.99', 'missing reference')");
		}

		[Test]
		public void Validate_MissingManifest_IsReported()
		{
			File.Delete(Path.Combine(_root, ContentValidator.ManifestPath));

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count);
			StringAssert.Contains("CatalogManifest.csv", issues[0].ToString());
		}

		[Test]
		public void Validate_NegativePrice_ReportsFileAndLine()
		{
			Replace("Catalogs/Classic/Food.csv", "classic.food.1,classic.food.1.name,500", "classic.food.1,classic.food.1.name,-5");

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count, Join(issues));
			Assert.AreEqual("Catalogs/Classic/Food.csv", issues[0].Path);
			Assert.AreEqual(2, issues[0].Line);
			StringAssert.Contains("classic.food.1.priceMinor", issues[0].Message);
		}

		[Test]
		public void Validate_RowCountMismatch_ReportsManifestLine()
		{
			Replace("CatalogManifest.csv", "Catalogs/Classic/Food.csv,14,", "Catalogs/Classic/Food.csv,15,");

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count, Join(issues));
			Assert.AreEqual("CatalogManifest.csv", issues[0].Path);
			Assert.Greater(issues[0].Line, 1);
			StringAssert.Contains("declares 15 rows, found 14", issues[0].Message);
		}

		[Test]
		public void Validate_ListedFileMissing_IsReported()
		{
			File.Delete(Path.Combine(_root, "Catalogs", "Classic", "Software.csv"));

			string text = Join(ContentValidator.Validate(_root));

			StringAssert.Contains("listed file not found: Catalogs/Classic/Software.csv", text);
		}

		[Test]
		public void Validate_UnlistedCsv_IsReported()
		{
			File.WriteAllText(Path.Combine(_root, "Catalogs", "Extra.csv"), "id\nclassic.extra\n", new UTF8Encoding(false));

			StringAssert.Contains("Catalogs/Extra.csv: CSV file is not listed", Join(ContentValidator.Validate(_root)));
		}

		[Test]
		public void Validate_GigWithUnknownRank_ReportsGigLine()
		{
			Replace("Catalogs/Classic/Gigs.csv", "classic.gig.01,classic.gig.01.name,60,1200,10,8,classic.rank.01", "classic.gig.01,classic.gig.01.name,60,1200,10,8,classic.rank.99");

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count, Join(issues));
			StringAssert.Contains("classic.gig.01.requiredRankId", issues[0].Message);
		}

		[Test]
		public void Validate_PresetWithUnknownEquipment_IsReported()
		{
			Replace("Definitions/Classic/PcPresets.json", "classic.pc.cpu.2", "classic.pc.cpu.99");

			string text = Join(ContentValidator.Validate(_root));

			StringAssert.Contains("Definitions/Classic/PcPresets.json", text);
			StringAssert.Contains("unknown item classic.pc.cpu.99", text);
		}

		[Test]
		public void Validate_BrokenDefinitionJson_ReportsLine()
		{
			File.WriteAllText(Path.Combine(_root, "Definitions", "Classic", "PcPresets.json"), "{\n\"schemaVersion\": 1,\n\"presets\": [\n}", new UTF8Encoding(false));

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count, Join(issues));
			Assert.AreEqual(4, issues[0].Line);
		}

		[Test]
		public void Validate_UnknownDefinitionFile_IsReported()
		{
			File.WriteAllText(Path.Combine(_root, "Definitions", "Classic", "Other.json"), "{}", new UTF8Encoding(false));

			StringAssert.Contains("Other.json: no reader is registered", Join(ContentValidator.Validate(_root)));
		}

		[Test]
		public void ParsePythonIssues_FormatsPathLineAndMessage()
		{
			string text = "Catalogs/Classic/Food.csv:3: classic.food.2.priceMinor: must not be negative\nGameData validation failed: 1 issue(s).\n";

			IReadOnlyList<ContentIssue> issues = ContentValidationCommand.ParsePythonIssues(text);

			Assert.AreEqual(1, issues.Count);
			Assert.AreEqual("Catalogs/Classic/Food.csv", issues[0].Path);
			Assert.AreEqual(3, issues[0].Line);
			StringAssert.Contains("priceMinor", issues[0].Message);
		}

		[Test]
		public void Describe_ListsEveryIssue()
		{
			List<ContentIssue> issues = new List<ContentIssue> { new ContentIssue("a.csv", 2, "bad"), new ContentIssue("b.csv", 0, "worse") };

			string report = ContentValidationCommand.Describe(issues);

			StringAssert.Contains("2 issue(s)", report);
			StringAssert.Contains("a.csv(2): bad", report);
			StringAssert.Contains("b.csv: worse", report);
		}
	}
}
