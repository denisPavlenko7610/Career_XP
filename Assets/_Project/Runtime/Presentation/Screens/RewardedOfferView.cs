using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RewardedOfferView : IDisposable
	{
		public const string RootName = "rewarded-offers";
		public const string EnergyButtonName = "rewarded-offer-energy";
		public const string ShiftButtonName = "rewarded-offer-shift";

		private const long RefreshMilliseconds = 1000;

		private readonly RewardedAdService _ads;
		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly Button _energyButton;
		private readonly Button _shiftButton;
		private readonly IVisualElementScheduledItem _refresh;
		private Guid _shiftOperationId;

		public RewardedOfferView(VisualElement parent, RewardedAdService ads, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_ads = ads ?? throw new ArgumentNullException(nameof(ads));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("rewarded-offers");
			_energyButton = CreateButton(EnergyButtonName);
			_shiftButton = CreateButton(ShiftButtonName);
			_energyButton.clicked += OnEnergyClicked;
			_shiftButton.clicked += OnShiftClicked;
			parent.Add(_root);
			_refresh = _root.schedule.Execute(Refresh).Every(RefreshMilliseconds);
			Refresh();
		}

		public VisualElement Root
		{
			get { return _root; }
		}

		public void OfferShiftBonus(Guid shiftOperationId)
		{
			_shiftOperationId = shiftOperationId;
			Refresh();
		}

		public void Refresh()
		{
			bool energy = _ads.CanOfferEnergy();
			long bonus = _shiftOperationId == Guid.Empty ? 0 : _ads.GetShiftBonus(_shiftOperationId);
			bool ready = _ads.IsReady;
			bool requesting = _ads.IsShowing;
			bool displayOffers = ready || requesting;

			_energyButton.style.display = energy && displayOffers ? DisplayStyle.Flex : DisplayStyle.None;
			_energyButton.text = requesting
				? _localization.Get("ads.loading")
				: _localization.Get("ads.offer.energy", AdRewardCommandHandler.EnergyReward.ToString(CultureInfo.InvariantCulture));
			_energyButton.SetEnabled(ready);

			_shiftButton.style.display = bonus > 0 && displayOffers ? DisplayStyle.Flex : DisplayStyle.None;
			_shiftButton.text = requesting
				? _localization.Get("ads.loading")
				: _localization.Get("ads.offer.shift", "$" + (bonus / 100m).ToString("N2", CultureInfo.InvariantCulture));
			_shiftButton.SetEnabled(ready);

			_root.style.display = (energy || bonus > 0) && displayOffers ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public void Dispose()
		{
			_refresh.Pause();
			_energyButton.clicked -= OnEnergyClicked;
			_shiftButton.clicked -= OnShiftClicked;
			_root.RemoveFromHierarchy();
		}

		private Button CreateButton(string name)
		{
			Button button = new Button();
			button.name = name;
			button.AddToClassList("button");
			button.AddToClassList("button-secondary");
			_root.Add(button);

			return button;
		}

		private void OnEnergyClicked()
		{
			_ = _ads.ShowForEnergyAsync();
			Refresh();
		}

		private void OnShiftClicked()
		{
			_ = _ads.ShowForShiftBonusAsync(_shiftOperationId);
			Refresh();
		}
	}
}
