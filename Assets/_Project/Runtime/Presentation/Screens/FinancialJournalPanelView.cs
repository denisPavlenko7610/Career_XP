using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class FinancialJournalPanelView
	{
		public const string RootName = "financial-journal-panel";
		public const string EntriesName = "financial-journal-entries";
		public const string EmptyName = "financial-journal-empty";

		private readonly ILocalizationService _localization;
		private readonly Label _title;
		private readonly Label _emptyMessage;
		private readonly VisualElement _entries;
		private FinancialJournalSnapshot _journal;
		private string _locale = "en";

		public FinancialJournalPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_locale = localization.CurrentLocale;
			VisualElement root = new VisualElement();
			root.name = RootName;
			root.AddToClassList("financial-journal-panel");
			_title = new Label();
			_title.name = "financial-journal-title";
			_title.AddToClassList("financial-journal-title");
			_emptyMessage = new Label();
			_emptyMessage.name = EmptyName;
			_emptyMessage.AddToClassList("financial-journal-empty");
			_entries = new VisualElement();
			_entries.name = EntriesName;
			_entries.AddToClassList("financial-journal-entries");
			root.Add(_title);
			root.Add(_emptyMessage);
			root.Add(_entries);
			parent.Add(root);
			RefreshLocalizedText();
			Clear();
		}

		public void Display(FinancialJournalSnapshot journal)
		{
			_journal = journal ?? throw new ArgumentNullException(nameof(journal));
			RefreshContent();
		}

		public void Clear()
		{
			_journal = FinancialJournalSnapshot.Empty;
			RefreshContent();
		}

		public void SetLocale(string locale)
		{
			_locale = locale;
			RefreshLocalizedText();
			RefreshContent();
		}

		public void RefreshLocalizedText()
		{
			_title.text = _localization.Get("finance.journal.title");
			_emptyMessage.text = _localization.Get("finance.journal.empty");
		}

		private void RefreshContent()
		{
			_entries.Clear();
			bool isEmpty = _journal == null || _journal.Entries.Count == 0;
			_emptyMessage.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;

			if (isEmpty)
			{
				return;
			}

			CultureInfo culture = GetCulture(_locale);

			for (int index = _journal.Entries.Count - 1; index >= 0; index--)
			{
				FinancialTransactionSnapshot transaction = _journal.Entries[index];
				VisualElement card = new VisualElement();
				card.name = "financial-journal-entry-" + transaction.OperationId;
				card.AddToClassList("financial-journal-entry");
				long totalDeltaCents = transaction.WalletDeltaCents + transaction.DepositDeltaCents;

				Label source = new Label(_localization.Get(transaction.SourceKey));
				source.AddToClassList("financial-journal-entry-source");

				Label amount = new Label(totalDeltaCents == 0
					? FormatMoney(transaction.AmountCents, culture)
					: FormatMoneyDelta(totalDeltaCents, culture));
				amount.AddToClassList("financial-journal-entry-amount");
				amount.EnableInClassList("financial-journal-entry-amount--positive", totalDeltaCents > 0);
				amount.EnableInClassList("financial-journal-entry-amount--negative", totalDeltaCents < 0);

				Label detail = new Label();
				detail.name = card.name + "-detail";
				detail.AddToClassList("financial-journal-entry-detail");
				long day = transaction.Minute / GameCalendar.MinutesPerDay + 1;
				int minuteOfDay = (int)(transaction.Minute % GameCalendar.MinutesPerDay);
				int hour = minuteOfDay / GameCalendar.MinutesPerHour;
				int minute = minuteOfDay % GameCalendar.MinutesPerHour;
				detail.text = _localization.Get(
					"finance.journal.entry",
					_localization.Get(GetTypeKey(transaction.Type)),
					day.ToString("N0", culture),
					hour.ToString("D2", culture),
					minute.ToString("D2", culture));

				VisualElement info = new VisualElement();
				info.AddToClassList("financial-journal-entry-info");
				info.Add(source);
				info.Add(detail);
				card.Add(info);
				card.Add(amount);
				_entries.Add(card);
			}
		}

		private static string GetTypeKey(FinancialTransactionType type)
		{
			switch (type)
			{
				case FinancialTransactionType.Income:
					return "finance.journal.type.income";
				case FinancialTransactionType.Expense:
					return "finance.journal.type.expense";
				case FinancialTransactionType.BankDeposit:
					return "finance.journal.type.bank_deposit";
				case FinancialTransactionType.BankWithdrawal:
					return "finance.journal.type.bank_withdrawal";
				case FinancialTransactionType.Interest:
					return "finance.journal.type.interest";
				case FinancialTransactionType.UnpaidRent:
					return "finance.journal.type.unpaid_rent";
				default:
					throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported financial transaction type");
			}
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			return RoomText.FormatMoney(cents, culture);
		}

		private static string FormatMoneyDelta(long cents, CultureInfo culture)
		{
			string sign = cents > 0 ? "+" : cents < 0 ? "−" : string.Empty;

			return sign + RoomText.FormatMoney(Math.Abs(cents), culture);
		}

		private static CultureInfo GetCulture(string locale)
		{
			switch (locale)
			{
				case "uk":
					return CultureInfo.GetCultureInfo("uk-UA");
				case "ru":
					return CultureInfo.GetCultureInfo("ru-RU");
				default:
					return CultureInfo.GetCultureInfo("en-US");
			}
		}
	}
}