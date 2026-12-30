using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RD.DependencyInjection;
using RD.Localization;
using RD.Notifications;
using RD.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class SessionShellScreen : MonoBehaviour
	{
		private ILocalizationService _localization;
		private IScreenNavigatorFactory _navigatorFactory;
		private GameSession _session;
		private GameSessionProjectionQueryService _projectionQuery;
		private GameSessionLifecycleService _lifecycle;
		private IGameSessionSavePort _savePort;
		private ISettingsService _settings;
		private AutoSaveCommandService _autoSaveCommands;
		private NotificationCenter _notificationCenter;
		[SerializeField]
		private NotificationAssets _notificationAssets;
		[SerializeField]
		private VisualTreeAsset _notificationStack;
		private SessionShellView _view;
		private SessionMenuView _menuView;
		private SessionScreenLifecycle _screenLifecycle;
		private CancellationTokenSource _lifetimeCancellation;
		private VisualElement _eventRoot;
		private int _transitionVersion;
		private int _lastBackHandledFrame = -1;
		private RewardedAdService _rewardedAds;
		private RewardedOfferView _rewardedOffers;
		private ActivityRunner _activities;
		private SessionActivityGate _activityGate;
		private SessionActivityCommandController _activityCommands;
		private SessionTradeCommandController _tradeCommands;
		private ActivityProgressView _activityProgress;
		private BusinessIncomeTicker _businessIncome;
		private PanelSettings _panelSettings;
		private Vector2Int _originalResolution;
		private Vector2Int _screenSize;
		private Rect _safeArea;

		private const long AdvertisingStartDelayMilliseconds = 1000;
		private const string SleepNameKey = "classic.rest.2.name";
		private const string RestPrefix = "classic.rest.";
		private const string FoodPrefix = "classic.food.";

		public SessionShellView View
		{
			get { return _view; }
		}

		public SessionMenuView Menu
		{
			get { return _menuView; }
		}

		[Inject]
		public void Construct(
			ILocalizationService localization,
			IScreenNavigatorFactory navigatorFactory,
			GameSession session,
			GameSessionProjectionQueryService projectionQuery,
			GameSessionLifecycleService lifecycle,
			IGameSessionSavePort savePort,
			ISettingsService settings,
			NotificationCenter notificationCenter,
			AutoSaveCommandService autoSaveCommands,
			RewardedAdService rewardedAds,
			ActivityRunner activities,
			SessionActivityGate activityGate,
			SessionActivityCommandController activityCommands,
			SessionTradeCommandController tradeCommands,
			BusinessIncomeTicker businessIncome
		)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_navigatorFactory = navigatorFactory ?? throw new ArgumentNullException(nameof(navigatorFactory));
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_projectionQuery = projectionQuery ?? throw new ArgumentNullException(nameof(projectionQuery));
			_lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
			_savePort = savePort ?? throw new ArgumentNullException(nameof(savePort));
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_notificationCenter = notificationCenter ?? throw new ArgumentNullException(nameof(notificationCenter));
			_rewardedAds = rewardedAds ?? throw new ArgumentNullException(nameof(rewardedAds));
			_activityGate = activityGate ?? throw new ArgumentNullException(nameof(activityGate));
			_activityCommands = activityCommands ?? throw new ArgumentNullException(nameof(activityCommands));
			_tradeCommands = tradeCommands ?? throw new ArgumentNullException(nameof(tradeCommands));
			_activities = activities ?? throw new ArgumentNullException(nameof(activities));
			_businessIncome = businessIncome ?? throw new ArgumentNullException(nameof(businessIncome));
			_autoSaveCommands = autoSaveCommands ?? throw new ArgumentNullException(nameof(autoSaveCommands));
		}

		private void Start()
		{
			_ = _localization.SetLocaleAsync(_settings.Get(UserPreferenceKeys.Locale));
			UIDocument document = GetComponent<UIDocument>();
			_eventRoot = document.rootVisualElement;
			_panelSettings = document.panelSettings;
			_originalResolution = _panelSettings == null ? Vector2Int.zero : _panelSettings.referenceResolution;
			_eventRoot.RegisterCallback<KeyDownEvent>(OnBackKeyDown, TrickleDown.TrickleDown);
			_eventRoot.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
			_menuView = new SessionMenuView(_eventRoot, _localization, _settings);
			_view = new SessionShellView(
				_eventRoot,
				_localization,
				_navigatorFactory,
				_projectionQuery,
				_notificationCenter,
				_notificationAssets,
				_notificationStack);
			VisualElement shellRoot = _eventRoot.Q<VisualElement>(className: "shell-root");
			_rewardedOffers = new RewardedOfferView(shellRoot ?? _eventRoot, _rewardedAds, _localization);
			_rewardedOffers.Root.PlaceBehind(_menuView.Root);
			_activityProgress = new ActivityProgressView(shellRoot ?? _eventRoot, _activities, _localization);
			_activityProgress.Root.PlaceBehind(_menuView.Root);
			_activities.StateChanged += OnActivityStateChanged;
			_menuView.PrivacyOptionsRequested += OnPrivacyOptionsRequested;
			_eventRoot.schedule.Execute(_rewardedAds.Initialize).StartingIn(AdvertisingStartDelayMilliseconds);
			_lifetimeCancellation = new CancellationTokenSource();
			_activityCommands.Attach(_view, _rewardedOffers, _lifetimeCancellation.Token);
			_tradeCommands.Attach(_view);
			_view.CareerDisplayed += OnCareerDisplayed;
			_view.MenuRequested += OnMenuRequested;
			_screenLifecycle = new SessionScreenLifecycle(_session);
			_screenLifecycle.StateChanged += OnSessionStateChanged;
			_screenLifecycle.Attach();
			_menuView.ContinueRequested += OnContinueRequested;
			_menuView.NewGameRequested += OnNewGameRequested;
			_menuView.ExitRequested += OnExitRequested;
			_menuView.ResetConfirmed += OnResetConfirmed;
			_menuView.RecoveryRetryRequested += OnRecoveryRetryRequested;
			_menuView.BackupRecoveryConfirmed += OnBackupRecoveryConfirmed;
			_view.RefreshProjection();
			_ = RefreshContinueStatusAsync();
		}

		private void OnCareerDisplayed(CareerWorkProjection career)
		{
			List<string> rankNameKeys = new List<string>();
			int currentRankIndex = -1;

			if (career != null)
			{
				for (int index = 0; index < career.Ranks.Count; index++)
				{
					rankNameKeys.Add(career.Ranks[index].NameKey);

					if (career.Ranks[index].Id == career.CurrentRank.Id)
					{
						currentRankIndex = index;
					}
				}
			}

			_menuView?.ShowCareer(rankNameKeys, currentRankIndex);
		}

		private void Update()
		{
			UpdateScreenLayout();
			UpdateActivity();
			UpdateBusinessIncome();
			_view?.SetMotionEnabled(_menuView.AnimationsEnabled && !_menuView.IsVisible);

			if (_lastBackHandledFrame == Time.frameCount)
			{
				return;
			}

			Keyboard keyboard = Keyboard.current;

			if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
			{
				HandleBack();
			}
		}

		private void UpdateScreenLayout()
		{
			Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);

			if (_view == null || (_screenSize == screenSize && _safeArea == Screen.safeArea))
			{
				return;
			}

			_screenSize = screenSize;
			_safeArea = Screen.safeArea;
			float dpi = Application.isEditor ? 0f : Screen.dpi;
			Vector2Int resolution = ScreenLayout.GetReferenceResolution(screenSize, dpi);

			if (_panelSettings != null)
			{
				_panelSettings.referenceResolution = resolution;
			}

			RectOffset insets = ScreenLayout.GetSafeInsets(_safeArea, screenSize, resolution);
			_view.SetSafeArea(insets);
			_menuView.SetSafeArea(insets);
			_activityProgress.Root.style.marginBottom = insets.bottom;
		}

		private RoomPose GetRoomPose()
		{
			if (!_activities.IsRunning)
			{
				return RoomPose.Idle;
			}

			return _activities.NameKey == SleepNameKey ? RoomPose.Sleeping
				: _activities.NameKey.StartsWith(RestPrefix, StringComparison.Ordinal)
					|| _activities.NameKey.StartsWith(FoodPrefix, StringComparison.Ordinal) ? RoomPose.Idle
				: RoomPose.Working;
		}

		private void UpdateActivity()
		{
			if (IsGamePaused() || !_activities.IsRunning)
			{
				return;
			}

			_activities.Tick(Time.deltaTime, !_autoSaveCommands.IsBusy);
			_activityProgress.RefreshProgress();
		}

		private void UpdateBusinessIncome()
		{
			if (!IsGamePaused() && _businessIncome.Tick(Time.unscaledDeltaTime))
			{
				_view.ShowBalance(_session.State.Character.MoneyMinor);
			}
		}

		private bool IsGamePaused()
		{
			return _view == null || _menuView == null || _menuView.IsVisible || _rewardedAds.IsShowing;
		}

		private void OnApplicationPause(bool isPaused)
		{
			if (isPaused)
			{
				_businessIncome?.Save();
			}
		}

		private void OnActivityStateChanged()
		{
			_rewardedOffers?.Root.SetEnabled(!_activities.IsRunning);
			_view?.SetRoomPose(GetRoomPose());
		}

		private void OnBackKeyDown(KeyDownEvent inputEvent)
		{
			if (inputEvent.keyCode != KeyCode.Escape)
			{
				return;
			}

			if (_lastBackHandledFrame == Time.frameCount)
			{
				if (GetOpenConfirmationDialog() == null)
				{
					inputEvent.PreventDefault();
					inputEvent.StopImmediatePropagation();
				}

				return;
			}

			if (GetOpenConfirmationDialog() != null)
			{
				_lastBackHandledFrame = Time.frameCount;

				return;
			}

			inputEvent.PreventDefault();
			inputEvent.StopImmediatePropagation();
			HandleBack();
		}

		private void OnNavigationCancel(NavigationCancelEvent inputEvent)
		{
			if (_lastBackHandledFrame == Time.frameCount)
			{
				if (GetOpenConfirmationDialog() == null)
				{
					inputEvent.PreventDefault();
					inputEvent.StopImmediatePropagation();
				}

				return;
			}

			if (GetOpenConfirmationDialog() != null)
			{
				_lastBackHandledFrame = Time.frameCount;

				return;
			}

			inputEvent.PreventDefault();
			inputEvent.StopImmediatePropagation();
			HandleBack();
		}

		private void HandleBack()
		{
			_lastBackHandledFrame = Time.frameCount;

			VisualElement openDialog = GetOpenConfirmationDialog();

			if (openDialog != null)
			{
				using (NavigationCancelEvent cancelEvent = NavigationCancelEvent.GetPooled())
				{
					cancelEvent.target = openDialog;
					openDialog.SendEvent(cancelEvent);
				}

				return;
			}

			if (_menuView != null && _menuView.IsVisible)
			{
				if (_menuView.IsSettingsVisible || _menuView.IsRecoveryVisible)
				{
					_menuView.ShowMenu();
				}

				return;
			}

			if (_view != null && _view.TryNavigateBack())
			{
				return;
			}

			_businessIncome.Save();
			_menuView?.ShowMenu();
		}

		private VisualElement GetOpenConfirmationDialog()
		{
			if (_eventRoot == null)
			{
				return null;
			}

			VisualElement openDialog = null;
			_eventRoot.Query<VisualElement>(className: ConfirmationDialogView.OverlayClassName).ForEach(dialog =>
			{
				if (openDialog == null && dialog.resolvedStyle.display == DisplayStyle.Flex)
				{
					openDialog = dialog;
				}
			});

			return openDialog;
		}

		private void OnSessionStateChanged()
		{
			_activityGate.CancelIfSessionChanged();
			_view?.RefreshProjection();
		}

		private void OnPrivacyOptionsRequested()
		{
			_rewardedAds.ShowPrivacyOptions();
		}

		private void OnMenuRequested()
		{
			_menuView?.SetPrivacyOptionsVisible(_rewardedAds.IsPrivacyOptionsRequired);
			_businessIncome.Save();
			_menuView?.ShowMenu();
		}

		private void OnDestroy()
		{
			_transitionVersion = checked(_transitionVersion + 1);

			if (_activities != null)
			{
				_activities.Cancel();
				_activities.StateChanged -= OnActivityStateChanged;
			}

			_activityProgress?.Dispose();

			if (_panelSettings != null)
			{
				_panelSettings.referenceResolution = _originalResolution;
			}

			if (_eventRoot != null)
			{
				_eventRoot.UnregisterCallback<KeyDownEvent>(OnBackKeyDown, TrickleDown.TrickleDown);
				_eventRoot.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
				_eventRoot = null;
			}

			if (_lifetimeCancellation != null)
			{
				_lifetimeCancellation.Cancel();
				_lifetimeCancellation.Dispose();
				_lifetimeCancellation = null;
			}

			if (_view != null)
			{
				_view.CareerDisplayed -= OnCareerDisplayed;
				_view.MenuRequested -= OnMenuRequested;
			}

			_activityCommands?.Detach();
			_tradeCommands?.Detach();

			if (_menuView != null)
			{
				_menuView.ContinueRequested -= OnContinueRequested;
				_menuView.NewGameRequested -= OnNewGameRequested;
				_menuView.ExitRequested -= OnExitRequested;
				_menuView.ResetConfirmed -= OnResetConfirmed;
				_menuView.RecoveryRetryRequested -= OnRecoveryRetryRequested;
				_menuView.BackupRecoveryConfirmed -= OnBackupRecoveryConfirmed;
				_menuView.PrivacyOptionsRequested -= OnPrivacyOptionsRequested;
				_menuView.Dispose();
			}

			if (_screenLifecycle != null)
			{
				_screenLifecycle.StateChanged -= OnSessionStateChanged;
				_screenLifecycle.Dispose();
				_screenLifecycle = null;
			}

			_rewardedOffers?.Dispose();
			_view?.Dispose();
		}

		private void OnContinueRequested()
		{
			_ = RunTransitionAsync(() => _lifecycle.ContinueAsync());
		}

		private void OnNewGameRequested()
		{
			long seed = DateTime.UtcNow.Ticks;
			_ = RunTransitionAsync(() => _lifecycle.StartNewAsync(seed));
		}

		private void OnExitRequested()
		{
			if (SessionMenuView.SupportsExitAction(Application.platform))
			{
				Application.Quit();
			}
		}

		private void OnResetConfirmed()
		{
			_ = RunTransitionAsync(() => _lifecycle.ResetAsync(true));
		}

		private void OnRecoveryRetryRequested()
		{
			_ = RunTransitionAsync(() => _lifecycle.ContinueAsync());
		}

		private void OnBackupRecoveryConfirmed()
		{
			_ = RunTransitionAsync(() => _lifecycle.ContinueFromBackupAsync(true));
		}

		private async Awaitable RefreshContinueStatusAsync()
		{
			int version = _transitionVersion;
			SessionScreenLifecycle.RequestToken request = _screenLifecycle.CaptureRequest();

			try
			{
				SaveResult<GameSessionSaveData> result = await _savePort.LoadAsync(_lifetimeCancellation.Token);
				SaveStatus backupStatus = SaveStatus.NotFound;

				if (result.Status == SaveStatus.InvalidData || result.Status == SaveStatus.NotFound)
				{
					SaveResult<GameSessionSaveData> backup = await _savePort.LoadBackupAsync(_lifetimeCancellation.Token);
					backupStatus = backup.Status;
				}

				if (IsCurrentRequest(request, version))
				{
					_menuView?.SetRecoveryStatus(result.Status, backupStatus);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception)
			{
				if (IsCurrentRequest(request, version))
				{
					_menuView?.SetRecoveryStatus(SaveStatus.Failed, SaveStatus.Failed);
				}
			}
		}

		private async Awaitable RunTransitionAsync(Func<Task<SessionTransitionResult>> transition)
		{
			int version = checked(_transitionVersion + 1);
			_transitionVersion = version;
			_menuView?.SetBusy(true);

			try
			{
				SessionTransitionResult result = await transition();

				if (!IsCurrentTransition(version))
				{
					return;
				}

				if (!result.Succeeded)
				{
					_menuView.ShowTransitionResult(result);

					return;
				}

				_view?.RefreshProjection();

				if (result.Session == null)
				{
					_menuView.SetContinueStatus(SaveStatus.NotFound);
					_menuView.ShowMenu();
				}
				else
				{
					_menuView.SetContinueStatus(SaveStatus.Succeeded);
					_menuView.Hide();
				}
			}
			catch (Exception)
			{
				if (IsCurrentTransition(version))
				{
					_menuView?.ShowTransitionResult(SessionTransitionResult.Failure(SessionTransitionStatus.Failed));
				}
			}
			finally
			{
				if (IsCurrentTransition(version))
				{
					_menuView?.SetBusy(false);
				}
			}
		}

		private bool IsCurrentRequest(SessionScreenLifecycle.RequestToken request, int version)
		{
			return version == _transitionVersion && _screenLifecycle != null && _screenLifecycle.IsCurrent(request);
		}

		private bool IsCurrentTransition(int version)
		{
			return version == _transitionVersion && _screenLifecycle != null && _screenLifecycle.IsAttached;
		}
	}
}