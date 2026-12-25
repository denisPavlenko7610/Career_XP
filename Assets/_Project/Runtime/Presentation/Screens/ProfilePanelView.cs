using System;
using System.Collections.Generic;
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
		public const string QuickActionsSectionName = "profile-quick-actions-section";
		public const string QuickActionsHeadingName = QuickActionsSectionName + SharedUiComponents.SectionTitleSuffix;
		public const string QuickWorkButtonName = "profile-quick-work";
		public const string QuickStudyButtonName = "profile-quick-study";
		public const string QuickFoodButtonName = "profile-quick-food";
		public const string QuickFoodFailureName = QuickFoodButtonName + "-failure";
		public const string QuickSleepButtonName = "profile-quick-sleep";
		public const string QuickSleepFailureName = QuickSleepButtonName + "-failure";

		private const string QuickFoodActionId = "classic.action.food_aid";
		private const string QuickSleepActionId = "classic.rest.2";

		private readonly ILocalizationService _localization;
		private readonly Label _careerSectionHeading;
		private readonly Label _moneySectionHeading;
		private readonly Label _needsSectionHeading;
		private readonly Label _quickActionsHeading;
		private readonly Label _rank;
		private readonly Label _xp;
		private readonly Label _karma;
		private readonly Label _pcRating;
		private readonly Label _money;
		private readonly NeedBarView _satiety;
		private readonly NeedBarView _energy;
		private readonly VisualElement _quickActionsSection;
		private readonly Button _quickWorkButton;
		private readonly Button _quickStudyButton;
		private readonly Button _quickFoodButton;
		private readonly Label _quickFoodFailure;
		private readonly Button _quickSleepButton;
		private readonly Label _quickSleepFailure;
		private string _locale = "en";
		private string _rankNameKey;
		private GameSnapshot _snapshot;
		private ActionQueryResult _quickFoodAction;
		private ActionQueryResult _quickSleepAction;
		private bool _hasSnapshot;
		private bool _hasQuickFoodAction;
		private bool _hasQuickSleepAction;
		private Guid _quickFoodBusyOperationId;
		private Guid _quickSleepBusyOperationId;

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

			careerSection.AddToClassList("profile-section--hero");
			VisualElement heroBackdrop = CreateDecoration("profile-hero-backdrop");
			heroBackdrop.pickingMode = PickingMode.Ignore;
			careerSection.Insert(0, heroBackdrop);
			_rank = CreateLabel(RankName);
			_rank.AddToClassList("profile-rank-title");
			_xp = CreateLabel(XpName);
			_xp.AddToClassList("profile-stat-tile");
			_xp.AddToClassList("profile-stat-tile--xp");
			_karma = CreateLabel(KarmaName);
			_karma.AddToClassList("profile-karma-chip");
			_pcRating = CreateLabel(PcRatingName);
			_pcRating.AddToClassList("profile-stat-tile");
			_pcRating.AddToClassList("profile-stat-tile--pc");
			VisualElement heroRow = CreateDecoration("profile-hero-row");
			VisualElement avatar = CreateDecoration("profile-avatar");
			avatar.pickingMode = PickingMode.Ignore;
			VisualElement heroIdentity = CreateDecoration("profile-hero-identity");
			heroIdentity.Add(_rank);
			heroIdentity.Add(_karma);
			heroRow.Add(avatar);
			heroRow.Add(heroIdentity);
			VisualElement statRow = CreateDecoration("profile-stat-row");
			statRow.Add(_xp);
			statRow.Add(_pcRating);
			careerContent.Add(heroRow);
			careerContent.Add(statRow);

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
			moneySection.AddToClassList("profile-section--money");
			moneyContent.Add(_money);

			VisualElement needsSection = SharedUiComponents.CreateSection(
				panel,
				NeedsSectionName,
				_localization.Get("profile.section.needs"));
			_needsSectionHeading = needsSection.Q<Label>(NeedsSectionHeadingName);
			VisualElement needsContent = needsSection.Q<VisualElement>(NeedsSectionName + SharedUiComponents.SectionContentSuffix);
			ConfigureSection(needsSection, _needsSectionHeading, needsContent);
			needsSection.AddToClassList("profile-section--needs");

			parent.Add(panel);
			_satiety = new NeedBarView(needsContent, SatietyName, "profile.satiety", NeedBarDirection.HigherIsBetter, _localization);
			_energy = new NeedBarView(needsContent, EnergyName, "profile.energy", NeedBarDirection.HigherIsBetter, _localization);
			VisualElement satietyRoot = needsContent.Q<VisualElement>(SatietyName);
			satietyRoot.AddToClassList("profile-meter");
			satietyRoot.AddToClassList("profile-meter--satiety");
			VisualElement energyRoot = needsContent.Q<VisualElement>(EnergyName);
			energyRoot.AddToClassList("profile-meter");
			energyRoot.AddToClassList("profile-meter--energy");

			_quickActionsSection = SharedUiComponents.CreateSection(
				panel,
				QuickActionsSectionName,
				_localization.Get("profile.quick.title"));
			_quickActionsHeading = _quickActionsSection.Q<Label>(QuickActionsHeadingName);
			VisualElement quickActionsContent = _quickActionsSection.Q<VisualElement>(QuickActionsSectionName + SharedUiComponents.SectionContentSuffix);
			ConfigureSection(_quickActionsSection, _quickActionsHeading, quickActionsContent);
			_quickActionsSection.AddToClassList("profile-section--actions");
			_quickWorkButton = CreateQuickActionButton(QuickWorkButtonName, _localization.Get("profile.quick.work"));
			_quickWorkButton.AddToClassList("profile-quick-action--work");
			_quickWorkButton.clicked += OnQuickWorkClicked;
			_quickStudyButton = CreateQuickActionButton(QuickStudyButtonName, _localization.Get("profile.quick.study"));
			_quickStudyButton.AddToClassList("profile-quick-action--study");
			_quickStudyButton.clicked += OnQuickStudyClicked;
			_quickFoodButton = CreateQuickActionButton(QuickFoodButtonName, _localization.Get("profile.quick.food"));
			_quickFoodButton.AddToClassList("profile-quick-action--food");
			_quickFoodButton.clicked += OnQuickFoodClicked;
			_quickFoodFailure = CreateQuickActionFailure(QuickFoodFailureName);
			_quickSleepButton = CreateQuickActionButton(QuickSleepButtonName, _localization.Get("profile.quick.sleep"));
			_quickSleepButton.AddToClassList("profile-quick-action--sleep");
			_quickSleepButton.clicked += OnQuickSleepClicked;
			_quickSleepFailure = CreateQuickActionFailure(QuickSleepFailureName);
			VisualElement navigationRow = CreateQuickActionRow("profile-quick-navigation-row");
			VisualElement workCell = CreateQuickActionCell(QuickWorkButtonName + "-cell", false);
			workCell.Add(_quickWorkButton);
			VisualElement studyCell = CreateQuickActionCell(QuickStudyButtonName + "-cell", true);
			studyCell.Add(_quickStudyButton);
			navigationRow.Add(workCell);
			navigationRow.Add(studyCell);
			quickActionsContent.Add(navigationRow);
			VisualElement recoveryRow = CreateQuickActionRow("profile-quick-recovery-row");
			VisualElement foodCell = CreateQuickActionCell(QuickFoodButtonName + "-cell", false);
			foodCell.Add(_quickFoodButton);
			foodCell.Add(_quickFoodFailure);
			VisualElement sleepCell = CreateQuickActionCell(QuickSleepButtonName + "-cell", true);
			sleepCell.Add(_quickSleepButton);
			sleepCell.Add(_quickSleepFailure);
			recoveryRow.Add(foodCell);
			recoveryRow.Add(sleepCell);
			quickActionsContent.Add(recoveryRow);

			Clear();
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action WorkRequested;

		public event Action StudyRequested;

		private static VisualElement CreateDecoration(string className)
		{
			VisualElement element = new VisualElement();
			element.name = className;
			element.AddToClassList(className);

			return element;
		}

		private static void ConfigureSection(VisualElement section, Label heading, VisualElement content)
		{
			section.AddToClassList("profile-section");
			heading.AddToClassList("profile-section-title");
			content.AddToClassList("profile-section-content");
		}

		public void Display(GameSnapshot snapshot, string rankNameKey, IReadOnlyList<ActionQueryResult> actions)
		{
			if (actions == null)
			{
				throw new ArgumentNullException(nameof(actions));
			}

			_snapshot = snapshot;
			_rankNameKey = rankNameKey;
			_hasQuickFoodAction = TryFindAction(actions, QuickFoodActionId, out _quickFoodAction);
			_hasQuickSleepAction = TryFindAction(actions, QuickSleepActionId, out _quickSleepAction);
			_hasSnapshot = true;
			RefreshText();
		}

		public void Clear()
		{
			_hasSnapshot = false;
			_rankNameKey = null;
			_hasQuickFoodAction = false;
			_hasQuickSleepAction = false;
			_quickFoodBusyOperationId = Guid.Empty;
			_quickSleepBusyOperationId = Guid.Empty;
			RefreshText();
		}

		public void SetBusy(Guid operationId, bool busy)
		{
			if (busy || operationId == Guid.Empty)
			{
				return;
			}

			if (_quickFoodBusyOperationId == operationId)
			{
				_quickFoodBusyOperationId = Guid.Empty;
			}
			else if (_quickSleepBusyOperationId == operationId)
			{
				_quickSleepBusyOperationId = Guid.Empty;
			}
			else
			{
				return;
			}

			RefreshQuickActions();
		}

		public void RefreshLocalizedText()
		{
			RefreshText();
		}

		public void ShowBalance(long moneyMinor)
		{
			if (_hasSnapshot)
			{
				_money.text = _localization.Get("profile.money", FormatMoney(moneyMinor));
			}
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
			_quickActionsHeading.text = _localization.Get("profile.quick.title");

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
				RefreshQuickActions();

				return;
			}

			CultureInfo culture = GetCulture(_locale);
			string rankName = string.IsNullOrWhiteSpace(_rankNameKey)
				? _localization.Get("profile.value.unavailable")
				: _localization.Get(_rankNameKey);
			_rank.text = _localization.Get("profile.rank", rankName);
			_xp.text = _localization.Get("profile.xp", _snapshot.Xp.ToString("N0", culture));
			_karma.text = _localization.Get(
				"profile.karma",
				_snapshot.Karma.ToString("N0", culture),
				_localization.Get(GetKarmaStatusKey(_snapshot.KarmaStatus)));
			_pcRating.text = _localization.Get("profile.pc-rating", _snapshot.PcRating.ToString("N0", culture));
			_money.text = _localization.Get("profile.money", FormatMoney(_snapshot.MoneyMinor));
			_satiety.SetValue(_snapshot.Satiety, StartingConfig.MaximumNeed);
			_energy.SetValue(_snapshot.Energy, StartingConfig.MaximumNeed);
			RefreshQuickActions();
		}

		private static Button CreateQuickActionButton(string name, string text)
		{
			Button button = new Button();
			button.name = name;
			button.text = text;
			button.AddToClassList("button");
			button.AddToClassList("button-primary");
			button.AddToClassList("profile-quick-action");

			return button;
		}

		private static VisualElement CreateQuickActionRow(string name)
		{
			VisualElement row = new VisualElement();
			row.name = name;
			row.AddToClassList("profile-quick-action-row");

			return row;
		}

		private static VisualElement CreateQuickActionCell(string name, bool isLast)
		{
			VisualElement cell = new VisualElement();
			cell.name = name;
			cell.AddToClassList("profile-quick-action-cell");
			cell.EnableInClassList("profile-quick-action-cell--last", isLast);

			return cell;
		}

		private static Label CreateQuickActionFailure(string name)
		{
			Label label = CreateLabel(name);
			label.AddToClassList("text-warning");
			label.AddToClassList("profile-quick-failure");
			label.style.display = DisplayStyle.None;

			return label;
		}

		private static bool TryFindAction(
			IReadOnlyList<ActionQueryResult> actions,
			string actionId,
			out ActionQueryResult result)
		{
			for (int index = 0; index < actions.Count; index++)
			{
				if (string.Equals(actions[index].ActionId.Value, actionId, StringComparison.Ordinal))
				{
					result = actions[index];

					return true;
				}
			}

			result = default;

			return false;
		}

		private void RefreshQuickActions()
		{
			_quickActionsSection.style.display = _hasSnapshot ? DisplayStyle.Flex : DisplayStyle.None;
			_quickWorkButton.text = _localization.Get("profile.quick.work");
			_quickStudyButton.text = _localization.Get("profile.quick.study");
			RefreshQuickAction(
				_quickFoodButton,
				_quickFoodFailure,
				"profile.quick.food",
				_hasQuickFoodAction,
				_quickFoodAction,
				_quickFoodBusyOperationId != Guid.Empty);
			RefreshQuickAction(
				_quickSleepButton,
				_quickSleepFailure,
				"profile.quick.sleep",
				_hasQuickSleepAction,
				_quickSleepAction,
				_quickSleepBusyOperationId != Guid.Empty);
		}

		private void RefreshQuickAction(
			Button button,
			Label failure,
			string localizationKey,
			bool hasAction,
			ActionQueryResult action,
			bool isBusy)
		{
			button.text = _localization.Get(isBusy ? "life.recovery.action.busy" : localizationKey);
			bool available = _hasSnapshot && hasAction && action.IsAvailable;
			button.SetEnabled(!isBusy && available);

			if (!_hasSnapshot || (hasAction && action.IsAvailable))
			{
				failure.text = string.Empty;
				failure.style.display = DisplayStyle.None;

				return;
			}

			failure.text = hasAction
				? _localization.Get(ActionCardView.GetFailureKey(action.Failure))
				: _localization.Get("action.result.failed");
			failure.style.display = DisplayStyle.Flex;
		}

		private void OnQuickFoodClicked()
		{
			SubmitQuickAction(_hasQuickFoodAction, _quickFoodAction, true);
		}

		private void OnQuickWorkClicked()
		{
			WorkRequested?.Invoke();
		}

		private void OnQuickStudyClicked()
		{
			StudyRequested?.Invoke();
		}

		private void OnQuickSleepClicked()
		{
			SubmitQuickAction(_hasQuickSleepAction, _quickSleepAction, false);
		}

		private void SubmitQuickAction(bool hasAction, ActionQueryResult action, bool isFood)
		{
			bool isBusy = isFood
				? _quickFoodBusyOperationId != Guid.Empty
				: _quickSleepBusyOperationId != Guid.Empty;

			if (!_hasSnapshot || isBusy || !hasAction || !action.IsAvailable)
			{
				return;
			}

			Action<PerformActionCommand> handler = ActionSubmitted;

			if (handler == null)
			{
				return;
			}

			PerformActionCommand command = new PerformActionCommand(action.ActionId, action.DurationMinutes, Guid.NewGuid());

			if (isFood)
			{
				_quickFoodBusyOperationId = command.OperationId;
			}
			else
			{
				_quickSleepBusyOperationId = command.OperationId;
			}

			RefreshQuickActions();

			try
			{
				handler.Invoke(command);
			}
			catch
			{
				SetBusy(command.OperationId, false);

				throw;
			}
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