using System;
using System.IO;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Localization;
using NUnit.Framework;
using RD.Localization;

namespace CareerXP.Tests
{
	public sealed class CsvLocalizationProviderTests
	{
		private const string Sample = "key,en,uk,ru\nhello,Hello,Привіт,Привет\ncount,Count: {0},Лічильник: {0},Счётчик: {0}\n";

		private static string RealCsv()
		{
			return File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Localization", "UIStrings.csv"));
		}

		[Test]
		public void TryGet_DefaultLocale_ReturnsEnglish()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(Sample);

			Assert.IsTrue(provider.TryGet("hello", null, out string text));
			Assert.AreEqual("Hello", text);
		}

		[Test]
		public void TryGet_WithArguments_FormatsInvariant()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(Sample);

			Assert.IsTrue(provider.TryGet("count", new object[] { 1234.5 }, out string text));
			Assert.AreEqual("Count: 1234.5", text);
		}

		[Test]
		public void TryGet_UnknownKey_ReturnsFalse()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(Sample);

			Assert.IsFalse(provider.TryGet("missing", null, out string text));
			Assert.IsNull(text);
		}

		[TestCase("uk", "Привіт")]
		[TestCase("ru", "Привет")]
		public void SetLocaleAsync_KnownLocale_SwitchesTextAndRaisesEvent(string locale, string expected)
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(Sample);
			LocaleChanged change = default(LocaleChanged);
			provider.LocaleChanged += c => change = c;

			provider.SetLocaleAsync(locale);

			Assert.IsTrue(provider.TryGet("hello", null, out string text));
			Assert.AreEqual(expected, text);
			Assert.AreEqual("en", change.PreviousLocale);
			Assert.AreEqual(locale, change.CurrentLocale);
		}

		[Test]
		public void SetLocaleAsync_UnknownLocale_IsRefused()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(Sample);

			Assert.Throws<ArgumentException>(() => provider.SetLocaleAsync("de"));
			Assert.AreEqual("en", provider.CurrentLocale, "A refused switch must keep the locale");
		}

		[Test]
		public void Constructor_DuplicateKey_IsRefusedWithLine()
		{
			CatalogImportException error = Assert.Throws<CatalogImportException>(
				() => new CsvLocalizationProvider("key,en,uk,ru\na,1,2,3\na,4,5,6\n"));

			StringAssert.Contains("duplicate key a", error.Message);
		}

		[Test]
		public void Constructor_MissingLanguageColumn_IsRefused()
		{
			Assert.Throws<CatalogImportException>(() => new CsvLocalizationProvider("key,en,uk\na,1,2\n"));
		}

		[Test]
		public void RealStrings_EveryKeyHasTextInAllLocales()
		{
			CatalogTable table = CatalogTable.Parse("UIStrings", RealCsv(), "key", "en", "uk", "ru");

			Assert.Greater(table.RowCount, 0);

			foreach (CatalogRow row in table.Rows)
			{
				foreach (string locale in new[] { "en", "uk", "ru" })
				{
					Assert.IsFalse(string.IsNullOrWhiteSpace(row.GetString(locale)), "Empty " + locale + " text for key " + row.GetString("key"));
				}
			}
		}

		[Test]
		public void RealStrings_PlaceholdersMatchAcrossLocales()
		{
			CatalogTable table = CatalogTable.Parse("UIStrings", RealCsv(), "key", "en", "uk", "ru");

			foreach (CatalogRow row in table.Rows)
			{
				int english = System.Text.RegularExpressions.Regex.Matches(row.GetString("en"), @"\{\d+\}").Count;

				Assert.AreEqual(english, System.Text.RegularExpressions.Regex.Matches(row.GetString("uk"), @"\{\d+\}").Count, "uk placeholders differ for " + row.GetString("key"));
				Assert.AreEqual(english, System.Text.RegularExpressions.Regex.Matches(row.GetString("ru"), @"\{\d+\}").Count, "ru placeholders differ for " + row.GetString("key"));
			}
		}
	}
}
