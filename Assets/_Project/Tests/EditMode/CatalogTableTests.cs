using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CatalogTableTests
	{
		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		[Test]
		public void Parse_QuotedFieldWithCommaAndQuote_KeepsText()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,name\na,\"Hello, \"\"World\"\"\"\n", "id", "name");

			Assert.AreEqual("Hello, \"World\"", table.Rows[0].GetString("name"));
		}

		[Test]
		public void Parse_Utf8Text_KeepsCyrillic()
		{
			string text = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes("id,name\na,Привіт\n"));

			CatalogTable table = CatalogTable.Parse("t", text, "id");

			Assert.AreEqual("Привіт", table.Rows[0].GetString("name"));
		}

		[Test]
		public void GetInt_CommaDecimalCulture_ReadsInvariant()
		{
			CultureInfo previous = CultureInfo.CurrentCulture;
			CultureInfo.CurrentCulture = new CultureInfo("de-DE");

			try
			{
				CatalogTable table = CatalogTable.Parse("t", "id,priceMinor\na,12500\n", "priceMinor");

				Assert.AreEqual(12500, table.Rows[0].GetInt("priceMinor"));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		[Test]
		public void GetDecimal_CommaDecimalCulture_ReadsInvariant()
		{
			CultureInfo previous = CultureInfo.CurrentCulture;
			CultureInfo.CurrentCulture = new CultureInfo("de-DE");

			try
			{
				CatalogTable table = CatalogTable.Parse("t", "id,ratingPoints\na,12.5\n", "ratingPoints");

				Assert.AreEqual(12.5m, table.Rows[0].GetDecimal("ratingPoints"));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		[Test]
		public void GetDecimal_Overflow_ReportsLineAndColumn()
		{
			CatalogTable table = CatalogTable.Parse("Equipment.csv", "id,ratingPoints\na,79228162514264337593543950336\n", "ratingPoints");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => table.Rows[0].GetDecimal("ratingPoints"));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("ratingPoints", exception.Message);
		}

		[Test]
		public void Parse_MissingRequiredColumn_ReportsTableAndColumn()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(
				() => CatalogTable.Parse("Food.csv", "id,nameKey\na,b\n", "id", "priceMinor"));

			StringAssert.Contains("Food.csv", exception.Message);
			StringAssert.Contains("priceMinor", exception.Message);
		}

		[Test]
		public void GetInt_NotANumber_ReportsLineAndColumn()
		{
			CatalogTable table = CatalogTable.Parse("Food.csv", "id,priceMinor\na,10\nb,abc\n", "priceMinor");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => table.Rows[1].GetInt("priceMinor"));

			Assert.AreEqual(3, exception.Line);
			StringAssert.Contains("priceMinor", exception.Message);
		}

		[Test]
		public void GetInt_EmptyField_IsRefusedNotZero()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,priceMinor\na,\n", "priceMinor");

			Assert.Throws<CatalogImportException>(() => table.Rows[0].GetInt("priceMinor"));
		}

		[Test]
		public void GetOptionalString_Empty_ReturnsNull()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,requirement\na,\n", "requirement");

			Assert.IsNull(table.Rows[0].GetOptionalString("requirement"));
		}

		[Test]
		public void Parse_RaggedRow_IsRefusedWithLine()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(
				() => CatalogTable.Parse("t", "id,name\na,b\nc\n"));

			Assert.Greater(exception.Line, 0);
		}

		[Test]
		public void Parse_NullText_IsRefused()
		{
			Assert.Throws<CatalogImportException>(() => CatalogTable.Parse("t", null));
		}

		[Test]
		public void Parse_BomPrefix_IsIgnored()
		{
			CatalogTable table = CatalogTable.Parse("t", "﻿id,name\na,b\n", "id");

			Assert.AreEqual("a", table.Rows[0].GetString("id"));
		}

		[Test]
		public void GameData_Manifest_EveryTableParsesWithDeclaredRowCount()
		{
			CatalogTable manifest = CatalogTable.Parse("CatalogManifest.csv", File.ReadAllText(Path.Combine(GameDataRoot, "CatalogManifest.csv"), Encoding.UTF8), "path", "rowCount");
			List<string> failures = new List<string>();

			foreach (CatalogRow row in manifest.Rows)
			{
				string path = row.GetString("path");
				CatalogTable table = CatalogTable.Parse(path, File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

				if (table.RowCount != row.GetInt("rowCount"))
				{
					failures.Add(path + " has " + table.RowCount + " rows, manifest says " + row.GetInt("rowCount"));
				}
			}

			CollectionAssert.IsEmpty(failures, string.Join("\n", failures));
		}

		[Test]
		public void GameData_StageAFiles_ExistAndHaveKeyColumn()
		{
			string[] files = Directory.GetFiles(Path.Combine(GameDataRoot, "Catalogs", "Classic"), "*.csv");

			Assert.GreaterOrEqual(files.Length, 15);

			foreach (string file in files)
			{
				CatalogTable.Parse(file, File.ReadAllText(file, Encoding.UTF8), "id");
			}
		}

		[Test]
		public void GameData_Balance_ReadsMoneyAsIntegerMinorUnits()
		{
			CatalogTable table = CatalogTable.Parse("Balance/Classic.csv", File.ReadAllText(Path.Combine(GameDataRoot, "Balance", "Classic.csv"), Encoding.UTF8), "id", "value", "unit");

			foreach (CatalogRow row in table.Rows)
			{
				if (row.GetString("unit") == "minor")
				{
					Assert.GreaterOrEqual(row.GetLong("value"), 0L, row.GetString("id"));
				}
			}
		}
	}
}
