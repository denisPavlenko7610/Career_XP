using System;
using System.Collections.Generic;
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

		private static string RealContentCsv()
		{
			return File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData", "Localization", "Strings.csv"));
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
		public void Constructor_SecondTable_FillsMissingKeysWithoutOverridingFirst()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(
				Sample,
				"key,en,uk,ru,de\nhello,Other,Інше,Другое,Hallo\nitem.name,Laptop,Ноутбук,Ноутбук,Laptop\n");

			Assert.IsTrue(provider.TryGet("hello", null, out string hello));
			Assert.AreEqual("Hello", hello);
			Assert.IsTrue(provider.TryGet("item.name", null, out string item));
			Assert.AreEqual("Laptop", item);

			provider.SetLocaleAsync("ru");

			Assert.IsTrue(provider.TryGet("item.name", null, out string localizedItem));
			Assert.AreEqual("Ноутбук", localizedItem);
		}

		[Test]
		public void Constructor_DuplicateKeyInsideSecondTable_IsRefused()
		{
			CatalogImportException error = Assert.Throws<CatalogImportException>(
				() => new CsvLocalizationProvider(Sample, "key,en,uk,ru\nb,1,2,3\nb,4,5,6\n"));

			StringAssert.Contains("duplicate key b", error.Message);
		}

		[Test]
		public void Constructor_NoTables_IsRefused()
		{
			Assert.Throws<ArgumentException>(() => new CsvLocalizationProvider());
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

		[Test]
		public void RealStrings_CareerWorkScreenKeysHaveTextInAllLocales()
		{
			CsvLocalizationProvider provider = new CsvLocalizationProvider(RealCsv(), RealContentCsv());
			List<string> keys = new List<string>
			{
				"career.work.title",
				"career.work.current-rank",
				"career.work.current-xp",
				"career.work.current-pay",
				"career.work.next-rank",
				"career.work.highest-rank",
				"career.work.status.available",
				"career.work.status.promotion-ready",
				"career.work.requirement.xp",
				"career.work.requirement.pc",
				"career.work.requirement.course",
				"career.work.requirement.karma",
				"career.work.requirement.tournament",
				"career.work.requirement.rank",
				"career.work.requirement.software",
				"career.work.orders.title",
				"career.work.orders.filter-available",
				"career.work.orders.filter-all",
				"career.work.orders.empty",
				"career.work.order.reward",
				"career.work.order.xp",
				"career.work.order.duration",
				"career.work.order.energy",
				"career.work.order.required-rank",
				"career.work.order.required-pc",
				"career.work.order.required-software"
			};

			for (int index = 1; index <= 21; index++)
			{
				keys.Add("classic.gig." + index.ToString("D2") + ".name");
			}

			for (int index = 1; index <= 10; index++)
			{
				keys.Add("classic.rank." + index.ToString("D2") + ".name");
			}

			keys.AddRange(new[]
			{
				"classic.course.algorithms.name",
				"classic.course.basics.name",
				"classic.course.cpp.name",
				"classic.course.csharp.name",
				"classic.course.management.name",
				"classic.course.sql.name",
				"classic.software.editor.name",
				"classic.software.graphics.name",
				"classic.software.ide.name",
				"classic.software.server.name",
				"classic.software.testing.name"
			});

			keys.AddRange(new[]
			{
				"software.panel.title",
				"software.panel.balance",
				"software.panel.unavailable",
				"software.panel.license-owned",
				"software.panel.license-unowned",
				"software.panel.price",
				"software.panel.purchase",
				"software.panel.unaffordable",
				"software.panel.busy",
				"software.panel.orders",
				"software.panel.no-orders",
				"software.panel.order-available",
				"software.panel.order-locked"
			});

			foreach (string locale in new[] { "en", "uk", "ru" })
			{
				provider.SetLocaleAsync(locale);

				foreach (string key in keys)
				{
					Assert.IsTrue(provider.TryGet(key, null, out string text), key + " missing " + locale);
					Assert.IsFalse(string.IsNullOrWhiteSpace(text), key + " empty in " + locale);
				}
			}
		}
	}
}
