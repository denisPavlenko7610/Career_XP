using System;
using System.Threading.Tasks;

namespace CareerXP.Presentation
{
	public sealed class RewardedAdService
	{
		private readonly GameSession _session;
		private readonly IAdvertisingPort _advertising;
		private readonly IGameSessionCommandHandlerProvider<AdRewardCommandHandler> _handlerProvider;
		private readonly AutoSaveCommandService _autoSave;

		public RewardedAdService(
			GameSession session,
			IAdvertisingPort advertising,
			IGameSessionCommandHandlerProvider<AdRewardCommandHandler> handlerProvider,
			AutoSaveCommandService autoSave)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_advertising = advertising ?? throw new ArgumentNullException(nameof(advertising));
			_handlerProvider = handlerProvider ?? throw new ArgumentNullException(nameof(handlerProvider));
			_autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
		}

		public bool IsShowing { get; private set; }

		public bool IsSupported
		{
			get { return _advertising.Status == PortStatus.Available; }
		}

		public bool IsReady
		{
			get { return !IsShowing && !_autoSave.IsBusy && _advertising.CanShowRewarded; }
		}

		public bool IsPrivacyOptionsRequired
		{
			get { return _advertising.IsPrivacyOptionsRequired; }
		}

		public void Initialize()
		{
			_advertising.Initialize();
		}

		public void ShowPrivacyOptions()
		{
			_advertising.ShowPrivacyOptions();
		}

		public static long CurrentUtcDay()
		{
			return DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay;
		}

		public bool CanOfferEnergy()
		{
			return IsSupported
				&& _handlerProvider.TryGetHandler(out AdRewardCommandHandler handler)
				&& handler.CanOfferEnergy(CurrentUtcDay());
		}

		public long GetShiftBonus(Guid shiftOperationId)
		{
			if (!IsSupported || !_handlerProvider.TryGetHandler(out AdRewardCommandHandler handler))
			{
				return 0;
			}

			return handler.GetShiftBonus(shiftOperationId, CurrentUtcDay());
		}

		public Task<bool> ShowForEnergyAsync()
		{
			Guid claimId = Guid.NewGuid();

			return ShowAsync(handler => handler.TryGrantEnergy(claimId, CurrentUtcDay()));
		}

		public Task<bool> ShowForShiftBonusAsync(Guid shiftOperationId)
		{
			return ShowAsync(handler => handler.TryGrantShiftBonus(shiftOperationId, CurrentUtcDay()));
		}

		private Task<bool> ShowAsync(Func<AdRewardCommandHandler, bool> grant)
		{
			if (!IsReady || !_session.HasState)
			{
				return Task.FromResult(false);
			}

			TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();
			Guid sessionId = _session.SessionId;
			IsShowing = true;
			_advertising.ShowRewarded(result =>
			{
				IsShowing = false;
				bool granted = result == RewardedAdResult.Earned
					&& _session.HasState
					&& _session.SessionId == sessionId
					&& _handlerProvider.TryGetHandler(out AdRewardCommandHandler handler)
					&& grant(handler);

				if (granted)
				{
					_ = _autoSave.SaveChangeAsync(_session);
				}

				completion.TrySetResult(granted);
			});

			return completion.Task;
		}
	}
}
