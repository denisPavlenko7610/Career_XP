using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class FinanceHubView
	{
		public const string OverviewTabName = "finance-tab-overview";
		public const string PropertyTabName = "finance-tab-property";
		public const string BusinessTabName = "finance-tab-business";
		public const string JournalTabName = "finance-tab-journal";
		public const string TotalName = "finance-overview-total";
		public const string ChangeName = "finance-overview-change";
		public const string ChartName = "finance-overview-chart";
		public const string CardPrefix = "finance-overview-card-";

		private const int ChangePeriodDays = 30;

		private static readonly string[] TabNames = { OverviewTabName, PropertyTabName, BusinessTabName, JournalTabName };
		private static readonly string[] TabKeys = { "finance.tab.overview", "finance.tab.property", "finance.tab.business", "finance.tab.journal" };

		private readonly ILocalizationService _localization;
		private readonly Button[] _tabs = new Button[TabNames.Length];
		private readonly VisualElement[] _sections = new VisualElement[TabNames.Length];
		private readonly Label _totalTitle;
		private readonly Label _total;
		private readonly Label _change;
		private readonly MoneyChartView _chart;
		private readonly OverviewCard _deposit;
		private readonly OverviewCard _housing;
		private readonly OverviewCard _transport;
		private readonly OverviewCard _business;
		private GameSessionProjection _projection;
		private string _locale;

		public FinanceHubView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_locale = localization.CurrentLocale;

			VisualElement tabs = new VisualElement();
			tabs.AddToClassList("sub-tabs");
			parent.Add(tabs);

			for (int index = 0; index < TabNames.Length; index++)
			{
				int tabIndex = index;
				_tabs[index] = SharedUiComponents.CreateSubTab(tabs, TabNames[index], () => ShowSection(tabIndex));
				_sections[index] = new VisualElement();
				_sections[index].AddToClassList("finance-section");
				parent.Add(_sections[index]);
			}

			VisualElement hero = new VisualElement();
			hero.AddToClassList("finance-hero");
			VisualElement summary = new VisualElement();
			summary.AddToClassList("finance-summary");
			_totalTitle = CreateLabel(summary, "finance-summary-title", "finance-summary-title");
			_total = CreateLabel(summary, TotalName, "finance-summary-total");
			_change = CreateLabel(summary, ChangeName, "finance-summary-change");
			hero.Add(summary);
			_chart = new MoneyChartView();
			_chart.name = ChartName;
			hero.Add(_chart);
			OverviewContent.Add(hero);

			VisualElement cards = new VisualElement();
			cards.AddToClassList("finance-cards");
			_deposit = new OverviewCard(cards, "deposit", () => ShowSection(3));
			_housing = new OverviewCard(cards, "housing", () => ShowSection(1));
			_transport = new OverviewCard(cards, "transport", () => ShowSection(1));
			_business = new OverviewCard(cards, "business", () => ShowSection(2));
			OverviewContent.Add(cards);

			ShowSection(0);
			RefreshLocalizedText();
		}

		public VisualElement OverviewContent
		{
			get { return _sections[0]; }
		}

		public VisualElement PropertyContent
		{
			get { return _sections[1]; }
		}

		public VisualElement BusinessContent
		{
			get { return _sections[2]; }
		}

		public VisualElement JournalContent
		{
			get { return _sections[3]; }
		}

		public void Display(GameSessionProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			ShowSection(0);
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
				_total.text = FormatMoney(checked(moneyMinor + _projection.Bank.DepositBalance.Cents), GetCulture(_locale));
			}
		}

		public void RefreshLocalizedText()
		{
			for (int index = 0; index < TabKeys.Length; index++)
			{
				_tabs[index].text = _localization.Get(TabKeys[index]);
			}

			RefreshContent();
		}

		private void ShowSection(int selected)
		{
			for (int index = 0; index < _sections.Length; index++)
			{
				_sections[index].style.display = index == selected ? DisplayStyle.Flex : DisplayStyle.None;
				_tabs[index].EnableInClassList("sub-tab--selected", index == selected);
			}
		}

		private void RefreshContent()
		{
			_totalTitle.text = _localization.Get("finance.overview.total");
			_deposit.Title.text = _localization.Get("finance.overview.deposit");
			_housing.Title.text = _localization.Get("finance.overview.housing");
			_transport.Title.text = _localization.Get("finance.overview.transport");
			_business.Title.text = _localization.Get("finance.overview.business");

			if (_projection == null)
			{
				_total.text = string.Empty;
				_change.text = string.Empty;
				_chart.SetValues(null);
				_chart.style.display = DisplayStyle.None;
				_deposit.Show(string.Empty, string.Empty);
				_housing.Show(string.Empty, string.Empty);
				_transport.Show(string.Empty, string.Empty);
				_business.Show(string.Empty, string.Empty);

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			long total = _projection.Bank.WalletBalance.Cents + _projection.Bank.DepositBalance.Cents;
			_total.text = FormatMoney(total, culture);
			RefreshHistory(total, culture);
			_deposit.Show(
				FormatMoney(_projection.Bank.DepositBalance.Cents, culture),
				_localization.Get("finance.overview.interest", "+" + FormatMoney(_projection.Bank.ProjectedInterest.Cents, culture)));
			RefreshHousing(culture);
			RefreshTransport(culture);

			BusinessProjection business = _projection.Business;
			_business.Show(
				business == null
					? string.Empty
					: _localization.Get("room.per_minute", FormatMoney(business.OwnedNetPerMinuteMinor, culture)),
				business == null
					? string.Empty
					: _localization.Get("finance.overview.owned", business.OwnedCount.ToString("N0", culture)));
		}

		private void RefreshHistory(long total, CultureInfo culture)
		{
			IReadOnlyList<FinancialTransactionSnapshot> entries = _projection.Snapshot.FinancialJournal.Entries;
			List<long> history = new List<long> { total };
			long periodStart = _projection.Snapshot.TotalMinutes - (long)ChangePeriodDays * GameCalendar.MinutesPerDay;
			long value = total;
			long change = 0;

			for (int index = entries.Count - 1; index >= 0; index--)
			{
				long delta = entries[index].WalletDeltaCents + entries[index].DepositDeltaCents;
				value -= delta;
				history.Add(value);

				if (entries[index].Minute >= periodStart)
				{
					change += delta;
				}
			}

			history.Reverse();
			_chart.SetValues(history);
			_chart.style.display = history.Count < 2 ? DisplayStyle.None : DisplayStyle.Flex;
			_change.text = _localization.Get("finance.overview.change", (change > 0 ? "+" : string.Empty) + FormatMoney(change, culture));
			_change.EnableInClassList("finance-summary-change--negative", change < 0);
		}

		private void RefreshHousing(CultureInfo culture)
		{
			if (_projection.Property != null)
			{
				foreach (HousingOptionProjection option in _projection.Property.Housing)
				{
					if (option.IsActive)
					{
						_housing.Show(
							_localization.Get(option.Definition.NameKey),
							FormatMoney(option.MonthlyCostMinor, culture) + " " + _localization.Get("finance.overview.per-month"));

						return;
					}
				}
			}

			_housing.Show(string.Empty, string.Empty);
		}

		private void RefreshTransport(CultureInfo culture)
		{
			if (_projection.Property != null)
			{
				foreach (TransportOptionProjection option in _projection.Property.Transport)
				{
					if (option.IsActive)
					{
						_transport.Show(
							_localization.Get(option.Definition.NameKey),
							FormatMoney(option.Definition.MaintenanceMinorMonthly, culture) + " " + _localization.Get("finance.overview.per-month"));

						return;
					}
				}
			}

			_transport.Show(_localization.Get("finance.overview.no-transport"), string.Empty);
		}

		private static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			parent.Add(label);

			return label;
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;
			numberFormat.CurrencyNegativePattern = 1;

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

		private sealed class OverviewCard
		{
			private readonly Label _value;
			private readonly Label _detail;

			public OverviewCard(VisualElement parent, string id, Action clicked)
			{
				Button card = new Button(clicked);
				card.name = CardPrefix + id;
				card.AddToClassList("finance-card");

				VisualElement picture = new VisualElement();
				picture.AddToClassList("finance-card-picture");
				picture.AddToClassList("finance-card-picture--" + id);
				card.Add(picture);

				Title = CreateLabel(card, card.name + "-title", "finance-card-title");
				_value = CreateLabel(card, card.name + "-value", "finance-card-value");
				_detail = CreateLabel(card, card.name + "-detail", "finance-card-detail");
				parent.Add(card);
			}

			public Label Title { get; }

			public void Show(string value, string detail)
			{
				_value.text = value;
				_detail.text = detail;
			}
		}
	}
}
