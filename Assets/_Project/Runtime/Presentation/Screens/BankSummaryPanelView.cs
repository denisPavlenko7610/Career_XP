using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class BankSummaryPanelView
	{
		public const string RootName = "bank-summary-panel";
		public const string WalletValueName = "bank-summary-wallet";
		public const string DepositValueName = "bank-summary-deposit";
		public const string MinimumValueName = "bank-summary-minimum";
		public const string InterestForecastValueName = "bank-summary-interest-forecast";
		public const string NextInterestValueName = "bank-summary-next-interest";

		private readonly ILocalizationService _localization;
		private readonly Label _title;
		private readonly Label _interestRule;
		private readonly Label _wallet;
		private readonly Label _deposit;
		private readonly Label _minimum;
		private readonly Label _interestForecast;
		private readonly Label _nextInterest;
		private BankProjection _projection;
		private string _locale = "en";

		public BankSummaryPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_locale = localization.CurrentLocale;
			VisualElement root = new VisualElement();
			root.name = RootName;
			root.AddToClassList("bank-summary-panel");
			_title = CreateLabel(root, "bank-summary-title", "bank-summary-title");
			_interestRule = CreateLabel(root, "bank-summary-interest-rule", "bank-summary-interest-rule");
			_wallet = CreateLabel(root, WalletValueName, "bank-summary-value");
			_deposit = CreateLabel(root, DepositValueName, "bank-summary-value");
			_minimum = CreateLabel(root, MinimumValueName, "bank-summary-value");
			_interestForecast = CreateLabel(root, InterestForecastValueName, "bank-summary-value");
			_nextInterest = CreateLabel(root, NextInterestValueName, "bank-summary-value");
			parent.Add(root);
			RefreshLocalizedText();
		}

		public void Display(BankProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			RefreshContent();
		}

		public void SetLocale(string locale)
		{
			_locale = locale;
			RefreshLocalizedText();
		}

		public void ShowBalance(long moneyMinor)
		{
			if (_projection != null)
			{
				_wallet.text = _localization.Get("finance.bank.wallet", FormatMoney(moneyMinor, GetCulture(_locale)));
			}
		}

		public void RefreshLocalizedText()
		{
			_title.text = _localization.Get("finance.bank.title");
			_interestRule.text = _localization.Get("finance.bank.interest_rule");
			RefreshContent();
		}

		private static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			parent.Add(label);

			return label;
		}

		private void RefreshContent()
		{
			if (_projection == null)
			{
				_wallet.text = string.Empty;
				_deposit.text = string.Empty;
				_minimum.text = string.Empty;
				_interestForecast.text = string.Empty;
				_nextInterest.text = string.Empty;

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_wallet.text = _localization.Get("finance.bank.wallet", FormatMoney(_projection.WalletBalance.Cents, culture));
			_deposit.text = _localization.Get("finance.bank.deposit", FormatMoney(_projection.DepositBalance.Cents, culture));
			_minimum.text = _localization.Get("finance.bank.minimum", FormatMoney(_projection.MinimumBalanceThisMonth.Cents, culture));
			_interestForecast.text = _localization.Get("finance.bank.interest_forecast", FormatMoney(_projection.ProjectedInterest.Cents, culture));
			_nextInterest.text = _localization.Get(
				"finance.bank.next_interest",
				_projection.NextInterestMonth.ToString("N0", culture),
				(1).ToString("N0", culture),
				"00",
				"00");
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return (cents / 100m).ToString("C2", numberFormat);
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