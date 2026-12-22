using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ActionCardView : IDisposable
	{
		public const string TitleName = "action-card-title";
		public const string TimeName = "action-card-time";
		public const string CostName = "action-card-cost";
		public const string RewardName = "action-card-reward";
		public const string XpName = "action-card-xp";
		public const string EnergyName = "action-card-energy";
		public const string SatietyName = "action-card-satiety";
		public const string PcRatingName = "action-card-pc-rating";
		public const string RequirementsTitleName = "action-card-requirements-title";
		public const string MinimumEnergyName = "action-card-requirement-energy";
		public const string MinimumSatietyName = "action-card-requirement-satiety-min";
		public const string MaximumSatietyName = "action-card-requirement-satiety-max";
		public const string NoRequirementsName = "action-card-no-requirements";
		public const string FailureContainerName = "action-card-failure";
		public const string FailureIconName = "action-card-failure-icon";
		public const string FailureMessageName = "action-card-failure-message";
		public const string PerformButtonName = "action-card-perform";

		private readonly ILocalizationService _localization;
		private readonly Action<PerformActionCommand> _submitCommand;
		private readonly Label _title;
		private readonly Label _time;
		private readonly Label _cost;
		private readonly Label _reward;
		private readonly Label _xp;
		private readonly Label _energy;
		private readonly Label _satiety;
		private readonly Label _pcRating;
		private readonly VisualElement _requirements;
		private readonly VisualElement _failureContainer;
		private readonly Label _failureIcon;
		private readonly Label _failureMessage;
		private readonly Button _performButton;
		private ActionQueryResult _result;
		private Guid _sessionId;
		private Guid _operationId;
		private long _revision;
		private bool _isBusy;
		private bool _disposed;

		public ActionCardView(
			VisualElement parent,
			ActionQueryResult result,
			string localizedName,
			ILocalizationService localization,
			Action<PerformActionCommand> submitCommand
		)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_submitCommand = submitCommand ?? throw new ArgumentNullException(nameof(submitCommand));
			Root = new VisualElement();
			Root.name = "action-card-" + result.ActionId.Value;
			Root.AddToClassList("action-card");
			Root.AddToClassList("layout-column");
			Root.AddToClassList("surface");
			Root.AddToClassList("padding-4");

			_title = CreateLabel(TitleName, "text-title");
			_time = CreateLabel(TimeName, "text-body");
			_cost = CreateLabel(CostName, "text-body");
			_reward = CreateLabel(RewardName, "text-body");
			_xp = CreateLabel(XpName, "text-body");
			_energy = CreateLabel(EnergyName, "text-body");
			_satiety = CreateLabel(SatietyName, "text-body");
			_pcRating = CreateLabel(PcRatingName, "text-body");
			_requirements = new VisualElement();
			_requirements.name = "action-card-requirements";
			_requirements.AddToClassList("action-card-requirements");
			_failureContainer = new VisualElement();
			_failureContainer.name = FailureContainerName;
			_failureContainer.AddToClassList("action-card-failure");
			_failureContainer.AddToClassList("layout-row");
			_failureContainer.AddToClassList("surface-warning");
			_failureContainer.AddToClassList("padding-2");
			_failureIcon = CreateLabel(FailureIconName, "text-warning");
			_failureIcon.AddToClassList("action-card-failure-icon");
			_failureMessage = CreateLabel(FailureMessageName, "text-warning");
			_failureMessage.AddToClassList("action-card-failure-message");
			_failureContainer.Add(_failureIcon);
			_failureContainer.Add(_failureMessage);
			_performButton = new Button();
			_performButton.name = PerformButtonName;
			_performButton.AddToClassList("button");
			_performButton.AddToClassList("button-primary");
			_performButton.AddToClassList("action-card-perform");
			_performButton.clicked += OnPerformClicked;

			Root.Add(_title);
			Root.Add(_time);
			Root.Add(_cost);
			Root.Add(_reward);
			Root.Add(_xp);
			Root.Add(_energy);
			Root.Add(_satiety);
			Root.Add(_pcRating);
			Root.Add(_requirements);
			Root.Add(_failureContainer);
			Root.Add(_performButton);
			parent.Add(Root);
			Refresh(result, localizedName);
		}

		public VisualElement Root { get; }

		public void Refresh(ActionQueryResult result, string localizedName)
		{
			Refresh(result, localizedName, _sessionId, _revision);
		}

		public void Refresh(ActionQueryResult result, string localizedName, Guid sessionId, long revision)
		{
			if (string.IsNullOrWhiteSpace(localizedName))
			{
				throw new ArgumentException("A localized action name is required", nameof(localizedName));
			}

			if (_sessionId != sessionId)
			{
				_operationId = Guid.Empty;
				_isBusy = false;
			}
			else if (_revision != revision && !_isBusy)
			{
				_operationId = Guid.Empty;
			}

			_sessionId = sessionId;
			_revision = revision;
			_result = result;
			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			_title.text = localizedName;
			_time.text = _localization.Get("action.card.time", result.DurationMinutes.ToString("N0", culture));
			_cost.text = _localization.Get("action.card.cost", FormatMoney(result.CostMinor, culture));
			_reward.text = _localization.Get("action.card.reward", FormatMoney(result.RewardMinor, culture));
			_xp.text = _localization.Get("action.card.xp", FormatSigned(result.RewardXp, culture));
			_energy.text = _localization.Get("action.card.energy", FormatSigned(result.EnergyDelta, culture));
			_satiety.text = _localization.Get("action.card.satiety", FormatSigned(result.SatietyDelta, culture));
			_pcRating.style.display = result.TargetPcRating.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
			_pcRating.text = result.TargetPcRating.HasValue
				? _localization.Get("action.card.pc-rating", result.TargetPcRating.Value.ToString("N0", culture))
				: string.Empty;
			_performButton.text = _localization.Get(_isBusy ? "action.card.busy" : "action.card.perform");
			_performButton.SetEnabled(!_isBusy && result.IsAvailable);
			_failureContainer.style.display = result.IsAvailable ? DisplayStyle.None : DisplayStyle.Flex;
			_failureIcon.text = _localization.Get("ui.warning.icon");
			_failureMessage.text = result.IsAvailable
				? string.Empty
				: _localization.Get(GetFailureKey(result.Failure));
			RefreshRequirements(result, culture);
		}

		public void SetBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_isBusy = busy;
			_performButton.text = _localization.Get(_isBusy ? "action.card.busy" : "action.card.perform");
			_performButton.SetEnabled(!_isBusy && _result.IsAvailable);
		}

		public void SetBusy(Guid operationId, bool busy)
		{
			if (_disposed || operationId == Guid.Empty || _operationId != operationId)
			{
				return;
			}

			SetBusy(busy);

			if (!busy)
			{
				_operationId = Guid.Empty;
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_performButton.clicked -= OnPerformClicked;
			Root.RemoveFromHierarchy();
		}

		private void RefreshRequirements(ActionQueryResult result, CultureInfo culture)
		{
			_requirements.Clear();
			Label title = CreateLabel(RequirementsTitleName, "text-body");
			title.text = _localization.Get("action.card.requirements");
			_requirements.Add(title);
			bool hasRequirements = false;

			if (result.MinimumEnergy > 0)
			{
				AddRequirement(
					MinimumEnergyName,
					"action.card.requirement.energy",
					result.MinimumEnergy.ToString("N0", culture));
				hasRequirements = true;
			}

			if (result.MinimumSatiety > 0)
			{
				AddRequirement(
					MinimumSatietyName,
					"action.card.requirement.satiety.minimum",
					result.MinimumSatiety.ToString("N0", culture));
				hasRequirements = true;
			}

			if (result.MaximumSatiety.HasValue)
			{
				AddRequirement(
					MaximumSatietyName,
					"action.card.requirement.satiety.maximum",
					result.MaximumSatiety.Value.ToString("N0", culture));
				hasRequirements = true;
			}

			if (!hasRequirements)
			{
				Label noRequirements = CreateLabel(NoRequirementsName, "text-secondary");
				noRequirements.text = _localization.Get("action.card.requirements.none");
				_requirements.Add(noRequirements);
			}
		}

		private void AddRequirement(string name, string key, string value)
		{
			Label requirement = CreateLabel(name, "text-secondary");
			requirement.AddToClassList("action-card-requirement");
			requirement.text = _localization.Get(key, value);
			_requirements.Add(requirement);
		}

		private void OnPerformClicked()
		{
			if (_disposed || _isBusy || !_result.IsAvailable)
			{
				return;
			}

			if (_operationId == Guid.Empty)
			{
				_operationId = Guid.NewGuid();
			}

			PerformActionCommand command = new PerformActionCommand(
				_result.ActionId,
				_result.DurationMinutes,
				_operationId);
			Guid operationId = _operationId;
			SetBusy(true);

			try
			{
				_submitCommand(command);
			}
			catch
			{
				SetBusy(operationId, false);

				throw;
			}
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);
			label.AddToClassList("action-card-detail");

			return label;
		}

		private static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
		}

		private static string FormatSigned(int value, CultureInfo culture)
		{
			if (value > 0)
			{
				return "+" + value.ToString("N0", culture);
			}

			if (value < 0)
			{
				return "−" + Math.Abs((long)value).ToString("N0", culture);
			}

			return "0";
		}

		internal static string GetFailureKey(RequirementFailure failure)
		{
			switch (failure)
			{
				case RequirementFailure.EnergyTooLow:
					return "action.card.locked.energy";
				case RequirementFailure.SatietyTooLow:
					return "action.card.locked.satiety.minimum";
				case RequirementFailure.SatietyTooHigh:
					return "action.card.locked.satiety.maximum";
				case RequirementFailure.NotEnoughMoney:
					return "action.card.locked.money";
				case RequirementFailure.PcUpgradeAlreadyOwned:
					return "action.card.locked.pc-upgrade-owned";
				case RequirementFailure.XpTooLow:
					return "action.card.locked.xp";
				case RequirementFailure.KarmaTooLow:
					return "action.card.locked.karma";
				case RequirementFailure.PcRatingTooLow:
					return "action.card.locked.pc-rating";
				case RequirementFailure.TournamentWinsTooLow:
					return "action.card.locked.tournament";
				case RequirementFailure.RankTooLow:
					return "action.card.locked.rank";
				case RequirementFailure.CourseMissing:
					return "action.card.locked.course";
				case RequirementFailure.SoftwareMissing:
					return "action.card.locked.software";
				case RequirementFailure.NoAlternativeMet:
					return "action.card.locked.alternative";
				default:
					return "action.card.locked.unknown";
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