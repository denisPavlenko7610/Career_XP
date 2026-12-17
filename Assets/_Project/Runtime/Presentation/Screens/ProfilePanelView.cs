using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ProfilePanelView
	{
		public const string RankName = "profile-rank";
		public const string XpName = "profile-xp";
		public const string KarmaName = "profile-karma";
		public const string PcRatingName = "profile-pc-rating";
		public const string MoneyName = "profile-money";
		public const string SatietyName = "profile-satiety";
		public const string SatietyBarName = SatietyName + NeedBarView.BarSuffix;
		public const string SatietyValueName = SatietyName + NeedBarView.ValueSuffix;
		public const string EnergyName = "profile-energy";
		public const string EnergyBarName = EnergyName + NeedBarView.BarSuffix;
		public const string EnergyValueName = EnergyName + NeedBarView.ValueSuffix;
		public const string CareerSectionName = "profile-career-section";
		public const string CareerSectionHeadingName = CareerSectionName + SharedUiComponents.SectionTitleSuffix;
		public const string MoneySectionName = "profile-money-section";
		public const string MoneySectionHeadingName = MoneySectionName + SharedUiComponents.SectionTitleSuffix;
		public const string NeedsSectionName = "profile-needs-section";
		public const string NeedsSectionHeadingName = NeedsSectionName + SharedUiComponents.SectionTitleSuffix;

		private readonly ILocalizationService _localization;
		private readonly Label _careerSectionHeading;
		private readonly Label _moneySectionHeading;
		private readonly Label _needsSectionHeading;
		private readonly Label _rank;
		private readonly Label _xp;
		private readonly Label _karma;
		private readonly Label _pcRating;
		private readonly Label _money;
		private readonly NeedBarView _satiety;
		private readonly NeedBarView _energy;
		private string _locale = "en";
		private GameSnapshot _snapshot;
		private bool _hasSnapshot;

		public ProfilePanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));

			VisualElement panel = new VisualElement();
			panel.name = "profile-panel";
			panel.AddToClassList("profile-panel");
			panel.AddToClassList("layout-column");

			VisualElement careerSection = SharedUiComponents.CreateSection(
				panel,
				CareerSectionName,
				_localization.Get("profile.section.career"));
			_careerSectionHeading = careerSection.Q<Label>(CareerSectionHeadingName);
			VisualElement careerContent = careerSection.Q<VisualElement>(CareerSectionName + SharedUiComponents.SectionContentSuffix);
			ConfigureSection(careerSection, _careerSectionHeading, careerContent);

			_rank = CreateLabel(RankName);
			_xp = CreateLabel(XpName);
			_karma = CreateLabel(KarmaName);
			_pcRating = CreateLabel(PcRatingName);
			careerContent.Add(_rank);
			careerContent.Add(_xp);
			careerContent.Add(_karma);
			careerContent.Add(_pcRating);

			VisualElement moneySection = SharedUiComponents.CreateSection(
				panel,
				MoneySectionName,
				_localization.Get("profile.section.money"));
			_moneySectionHeading = moneySection.Q<Label>(MoneySectionHeadingName);
			VisualElement moneyContent = moneySection.Q<VisualElement>(MoneySectionName + SharedUiComponents.SectionContentSuffix);
			ConfigureSection(moneySection, _moneySectionHeading, moneyContent);

			_money = CreateLabel(MoneyName);
			_money.AddToClassList("text-financial");
			_money.AddToClassList("profile-money-value");
			moneyContent.Add(_money);

			VisualElement needsSection = SharedUiComponents.CreateSection(
				panel,
				NeedsSectionName,
				_localization.Get("profile.section.needs"));
			_needsSectionHeading = needsSection.Q<Label>(NeedsSectionHeadingName);
			VisualElement needsContent = needsSection.Q<VisualElement>(NeedsSectionName + SharedUiComponents.SectionContentSuffix);
			ConfigureSection(needsSection, _needsSectionHeading, needsContent);

			parent.Add(panel);
			_satiety = new NeedBarView(needsContent, SatietyName, "profile.satiety", NeedBarDirection.HigherIsBetter, _localization);
			_energy = new NeedBarView(needsContent, EnergyName, "profile.energy", NeedBarDirection.HigherIsBetter, _localization);
			VisualElement satietyRoot = needsContent.Q<VisualElement>(SatietyName);
			satietyRoot.AddToClassList("profile-meter");
			satietyRoot.AddToClassList("profile-meter--satiety");
			VisualElement energyRoot = needsContent.Q<VisualElement>(EnergyName);
			energyRoot.AddToClassList("profile-meter");
			energyRoot.AddToClassList("profile-meter--energy");
			Clear();
		}

		private static void ConfigureSection(VisualElement section, Label heading, VisualElement content)
		{
			section.AddToClassList("profile-section");
			heading.AddToClassList("profile-section-title");
			content.AddToClassList("profile-section-content");
		}

		public void Display(GameSnapshot snapshot)
		{
			_snapshot = snapshot;
			_hasSnapshot = true;
			RefreshText();
		}

		public void Clear()
		{
			_hasSnapshot = false;
			RefreshText();
		}

		public void RefreshLocalizedText()
		{
			RefreshText();
		}

		public void SetLocale(string locale)
		{
			_locale = string.IsNullOrWhiteSpace(locale) ? "en" : locale;
			RefreshText();
		}

		public string FormatMoney(long minorUnits)
		{
			CultureInfo culture = GetCulture(_locale);
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
		}

		private void RefreshText()
		{
			_careerSectionHeading.text = _localization.Get("profile.section.career");
			_moneySectionHeading.text = _localization.Get("profile.section.money");
			_needsSectionHeading.text = _localization.Get("profile.section.needs");

			if (!_hasSnapshot)
			{
				string unavailable = _localization.Get("profile.value.unavailable");
				_rank.text = _localization.Get("profile.rank", unavailable);
				_xp.text = _localization.Get("profile.xp", unavailable);
				_karma.text = _localization.Get("profile.karma", unavailable, unavailable);
				_pcRating.text = _localization.Get("profile.pc-rating", unavailable);
				_money.text = _localization.Get("profile.money", unavailable);
				_satiety.Clear();
				_energy.Clear();

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			_rank.text = _localization.Get("profile.rank", _localization.Get("profile.rank.novice"));
			_xp.text = _localization.Get("profile.xp", _snapshot.Xp.ToString("N0", culture));
			_karma.text = _localization.Get(
				"profile.karma",
				_snapshot.Karma.ToString("N0", culture),
				_localization.Get(GetKarmaStatusKey(_snapshot.KarmaStatus)));
			_pcRating.text = _localization.Get("profile.pc-rating", _snapshot.PcRating.ToString("N0", culture));
			_money.text = _localization.Get("profile.money", FormatMoney(_snapshot.MoneyMinor));
			_satiety.SetValue(_snapshot.Satiety, StartingConfig.MaximumNeed);
			_energy.SetValue(_snapshot.Energy, StartingConfig.MaximumNeed);
		}

		private static Label CreateLabel(string name)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList("text-primary");
			label.AddToClassList("profile-data-row");

			return label;
		}

		private static string GetKarmaStatusKey(KarmaStatus status)
		{
			switch (status)
			{
				case KarmaStatus.Lawbreaker:
					return "profile.karma.lawbreaker";
				case KarmaStatus.Unreliable:
					return "profile.karma.unreliable";
				case KarmaStatus.Citizen:
					return "profile.karma.citizen";
				case KarmaStatus.Reliable:
					return "profile.karma.reliable";
				case KarmaStatus.Exemplary:
					return "profile.karma.exemplary";
				default:
					throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown karma status");
			}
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