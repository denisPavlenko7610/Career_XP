using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using CareerXP.Infrastructure.Content;
using RD.Foundation;
using RD.Localization;
using UnityEngine;

namespace CareerXP.Infrastructure.Localization
{
	public sealed class CsvLocalizationProvider : ILocalizationProvider
	{
		public const string KeyColumn = "key";
		public const string DefaultLocale = "en";

		private static readonly string[] LocaleColumns = { "en", "uk", "ru" };

		private readonly Dictionary<string, Dictionary<string, string>> _texts;
		private string _currentLocale = DefaultLocale;

		public CsvLocalizationProvider(params string[] csvTexts)
		{
			if (csvTexts == null || csvTexts.Length == 0)
			{
				throw new ArgumentException("At least one localization table is required", nameof(csvTexts));
			}

			_texts = new Dictionary<string, Dictionary<string, string>>();

			foreach (string locale in LocaleColumns)
			{
				_texts[locale] = new Dictionary<string, string>();
			}

			foreach (string csvText in csvTexts)
			{
				AddTable(csvText);
			}
		}

		private void AddTable(string csvText)
		{
			CatalogTable table = CatalogTable.Parse("UIStrings", csvText, KeyColumn, "en", "uk", "ru");
			HashSet<string> tableKeys = new HashSet<string>();

			foreach (CatalogRow row in table.Rows)
			{
				string key = row.GetString(KeyColumn);

				if (!tableKeys.Add(key))
				{
					throw new CatalogImportException("UIStrings", row.Line, "duplicate key " + key);
				}

				if (_texts[DefaultLocale].ContainsKey(key))
				{
					continue;
				}

				foreach (string locale in LocaleColumns)
				{
					_texts[locale].Add(key, row.GetString(locale));
				}
			}
		}

		public string CurrentLocale
		{
			get { return _currentLocale; }
		}

		public IReadOnlyCollection<string> AvailableLocales
		{
			get { return LocaleColumns; }
		}

		public event Action<LocaleChanged> LocaleChanged;

		public bool TryGet(string key, object[] arguments, out string text)
		{
			if (!_texts[_currentLocale].TryGetValue(key, out string format))
			{
				text = null;

				return false;
			}

			text = arguments == null || arguments.Length == 0
				? format
				: string.Format(CultureInfo.InvariantCulture, format, arguments);

			return true;
		}

		public Awaitable SetLocaleAsync(string locale, CancellationToken cancellationToken = default)
		{
			if (!_texts.ContainsKey(locale))
			{
				throw new ArgumentException("Unknown locale " + locale, nameof(locale));
			}

			string previous = _currentLocale;
			_currentLocale = locale;

			if (previous != locale)
			{
				LocaleChanged?.Invoke(new LocaleChanged(previous, locale));
			}

			return AwaitableExtensions.Completed;
		}
	}
}
