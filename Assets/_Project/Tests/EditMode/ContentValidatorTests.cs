using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Editor.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ContentValidatorTests
	{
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
			Replace("CatalogManifest.csv", "Catalogs/Classic/Food.csv,8,", "Catalogs/Classic/Food.csv,9,");

			IReadOnlyList<ContentIssue> issues = ContentValidator.Validate(_root);

			Assert.AreEqual(1, issues.Count, Join(issues));
			Assert.AreEqual("CatalogManifest.csv", issues[0].Path);
			Assert.Greater(issues[0].Line, 1);
			StringAssert.Contains("declares 9 rows, found 8", issues[0].Message);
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
