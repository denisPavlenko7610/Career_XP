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
		private ActionCommandFeedbackService _actionFeedback;
		private IGameSessionPromotionCommandHandlerProvider _promotionCommandHandlerProvider;
		private IGameSessionGigWorkCommandHandlerProvider _gigWorkHandlerProvider;
		private IGameSessionPcEquipmentTradeCommandHandlerProvider _equipmentTradeHandlerProvider;
		private IGameSessionSoftwarePurchaseCommandHandlerProvider _softwarePurchaseHandlerProvider;
		private IGameSessionCoursePurchaseCommandHandlerProvider _coursePurchaseHandlerProvider;
		private IGameSessionCourseStudyCommandHandlerProvider _courseStudyHandlerProvider;
		private IGameSessionTournamentPlayCommandHandlerProvider _tournamentPlayHandlerProvider;
		private IGameSessionHousingChangeCommandHandlerProvider _housingChangeHandlerProvider;
		private IGameSessionHousingPurchaseCommandHandlerProvider _housingPurchaseHandlerProvider;
		private IGameSessionHousingSaleCommandHandlerProvider _housingSaleHandlerProvider;
		private IGameSessionTransportTradeCommandHandlerProvider _transportTradeHandlerProvider;
		private IGameSessionBusinessPurchaseCommandHandlerProvider _businessPurchaseHandlerProvider;
		private IGameSessionBusinessUpgradeCommandHandlerProvider _businessUpgradeHandlerProvider;
		private IGameSessionBankTransferCommandHandlerProvider _bankTransferHandlerProvider;
		private bool _bankCommandBusy;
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
		private readonly HashSet<ContentId> _busyActionIds = new HashSet<ContentId>();
		private readonly Dictionary<Guid, ContentId> _busyActionIdsByOperation = new Dictionary<Guid, ContentId>();
		private bool _equipmentPurchaseBusy;
		private bool _softwarePurchaseBusy;
		private bool _courseCommandBusy;
		private bool _tournamentCommandBusy;
		private bool _promotionCommandBusy;
		private bool _gigCommandBusy;
		private bool _propertyCommandBusy;
		private bool _businessCommandBusy;
		private RewardedAdService _rewardedAds;
		private RewardedOfferView _rewardedOffers;

		private const long AdvertisingStartDelayMilliseconds = 1000;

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
			ActionCommandFeedbackService actionFeedback,
			NotificationCenter notificationCenter,
			IGameSessionPromotionCommandHandlerProvider promotionCommandHandlerProvider,
			IGameSessionGigWorkCommandHandlerProvider gigWorkHandlerProvider,
			IGameSessionPcEquipmentTradeCommandHandlerProvider equipmentTradeHandlerProvider,
			IGameSessionSoftwarePurchaseCommandHandlerProvider softwarePurchaseHandlerProvider,
			IGameSessionCoursePurchaseCommandHandlerProvider coursePurchaseHandlerProvider,
			IGameSessionCourseStudyCommandHandlerProvider courseStudyHandlerProvider,
			IGameSessionTournamentPlayCommandHandlerProvider tournamentPlayHandlerProvider,
			IGameSessionHousingChangeCommandHandlerProvider housingChangeHandlerProvider,
			IGameSessionHousingPurchaseCommandHandlerProvider housingPurchaseHandlerProvider,
			IGameSessionHousingSaleCommandHandlerProvider housingSaleHandlerProvider,
			IGameSessionTransportTradeCommandHandlerProvider transportTradeHandlerProvider,
			IGameSessionBusinessPurchaseCommandHandlerProvider businessPurchaseHandlerProvider,
			IGameSessionBusinessUpgradeCommandHandlerProvider businessUpgradeHandlerProvider,
			IGameSessionBankTransferCommandHandlerProvider bankTransferHandlerProvider,
			AutoSaveCommandService autoSaveCommands,
			RewardedAdService rewardedAds
		)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_navigatorFactory = navigatorFactory ?? throw new ArgumentNullException(nameof(navigatorFactory));
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_projectionQuery = projectionQuery ?? throw new ArgumentNullException(nameof(projectionQuery));
			_lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
			_savePort = savePort ?? throw new ArgumentNullException(nameof(savePort));
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_actionFeedback = actionFeedback ?? throw new ArgumentNullException(nameof(actionFeedback));
			_notificationCenter = notificationCenter ?? throw new ArgumentNullException(nameof(notificationCenter));
			_promotionCommandHandlerProvider = promotionCommandHandlerProvider ?? throw new ArgumentNullException(nameof(promotionCommandHandlerProvider));
			_gigWorkHandlerProvider = gigWorkHandlerProvider ?? throw new ArgumentNullException(nameof(gigWorkHandlerProvider));
			_equipmentTradeHandlerProvider = equipmentTradeHandlerProvider ?? throw new ArgumentNullException(nameof(equipmentTradeHandlerProvider));
			_softwarePurchaseHandlerProvider = softwarePurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(softwarePurchaseHandlerProvider));
			_coursePurchaseHandlerProvider = coursePurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(coursePurchaseHandlerProvider));
			_courseStudyHandlerProvider = courseStudyHandlerProvider ?? throw new ArgumentNullException(nameof(courseStudyHandlerProvider));
			_tournamentPlayHandlerProvider = tournamentPlayHandlerProvider ?? throw new ArgumentNullException(nameof(tournamentPlayHandlerProvider));
			_bankTransferHandlerProvider = bankTransferHandlerProvider ?? throw new ArgumentNullException(nameof(bankTransferHandlerProvider));
			_housingChangeHandlerProvider = housingChangeHandlerProvider ?? throw new ArgumentNullException(nameof(housingChangeHandlerProvider));
			_housingPurchaseHandlerProvider = housingPurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(housingPurchaseHandlerProvider));
			_housingSaleHandlerProvider = housingSaleHandlerProvider ?? throw new ArgumentNullException(nameof(housingSaleHandlerProvider));
			_transportTradeHandlerProvider = transportTradeHandlerProvider ?? throw new ArgumentNullException(nameof(transportTradeHandlerProvider));
			_businessPurchaseHandlerProvider = businessPurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(businessPurchaseHandlerProvider));
			_businessUpgradeHandlerProvider = businessUpgradeHandlerProvider ?? throw new ArgumentNullException(nameof(businessUpgradeHandlerProvider));
			_rewardedAds = rewardedAds ?? throw new ArgumentNullException(nameof(rewardedAds));
			_autoSaveCommands = autoSaveCommands ?? throw new ArgumentNullException(nameof(autoSaveCommands));
		}

		private void Start()
		{
			_ = _localization.SetLocaleAsync(_settings.Get(UserPreferenceKeys.Locale));
			UIDocument document = GetComponent<UIDocument>();
			_eventRoot = document.rootVisualElement;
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
			_menuView.PrivacyOptionsRequested += OnPrivacyOptionsRequested;
			_eventRoot.schedule.Execute(_rewardedAds.Initialize).StartingIn(AdvertisingStartDelayMilliseconds);
			_view.ActionSubmitted += OnActionSubmitted;
			_view.PromotionSubmitted += OnPromotionSubmitted;
			_view.CareerDisplayed += OnCareerDisplayed;
			_view.GigSubmitted += OnGigSubmitted;
			_view.MenuRequested += OnMenuRequested;
			_view.EquipmentPurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_view.SoftwarePurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_view.CoursePurchaseSubmitted += OnCoursePurchaseSubmitted;
			_view.CourseStudySubmitted += OnCourseStudySubmitted;
			_view.TournamentPlaySubmitted += OnTournamentPlaySubmitted;
			_view.PropertyActionSubmitted += OnPropertyActionSubmitted;
			_view.BusinessActionSubmitted += OnBusinessActionSubmitted;
			_view.BankTransferSubmitted += OnBankTransferSubmitted;
			_actionFeedback.CommandHandled += OnActionCommandHandled;
			_screenLifecycle = new SessionScreenLifecycle(_session);
			_screenLifecycle.StateChanged += OnSessionStateChanged;
			_screenLifecycle.Attach();
			_lifetimeCancellation = new CancellationTokenSource();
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
			_view?.RefreshProjection();
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			if (_lifetimeCancellation == null || !_session.HasState)
			{
				_view?.SetActionCommandBusy(command.OperationId, false);

				return;
			}

			if (_busyActionIdsByOperation.ContainsKey(command.OperationId))
			{
				return;
			}

			if (!_busyActionIds.Add(command.ActionId))
			{
				_view?.SetActionCommandBusy(command.OperationId, false);

				return;
			}

			_busyActionIdsByOperation.Add(command.OperationId, command.ActionId);
			_view?.SetActionCommandBusy(command.OperationId, true);
			_ = _actionFeedback.ExecuteAsync(command, _lifetimeCancellation.Token);
		}

		private void ShowRoomResult(AutoSaveCommandResult result)
		{
			if (_view != null && _view.IsRoomVisible)
			{
				_actionFeedback.ShowResult(result);
			}
		}

		private void OnPrivacyOptionsRequested()
		{
			_rewardedAds.ShowPrivacyOptions();
		}

		private void OnMenuRequested()
		{
			_menuView?.SetPrivacyOptionsVisible(_rewardedAds.IsPrivacyOptionsRequired);
			_menuView?.ShowMenu();
		}

		private void OnGigSubmitted(ContentId gigId)
		{
			if (_gigCommandBusy
				|| _lifetimeCancellation == null
				|| !_session.HasState
				|| !_gigWorkHandlerProvider.TryGetHandler(out GigWorkCommandHandler handler))
			{
				return;
			}

			_gigCommandBusy = true;
			_view?.SetGigCommandBusy(true);
			_ = ExecuteGigAsync(handler, gigId);
		}

		private async Task ExecuteGigAsync(GigWorkCommandHandler handler, ContentId gigId)
		{
			try
			{
				PerformGigCommand command = new PerformGigCommand(gigId, Guid.NewGuid());
				await _actionFeedback.ExecuteGigAsync(handler, command, _lifetimeCancellation.Token);
				_rewardedOffers?.OfferShiftBonus(command.OperationId);
			}
			finally
			{
				_gigCommandBusy = false;
				_view?.SetGigCommandBusy(false);
			}
		}

		private void OnActionCommandHandled(PerformActionCommand command)
		{
			if (_busyActionIdsByOperation.TryGetValue(command.OperationId, out ContentId actionId)
				&& actionId == command.ActionId)
			{
				_busyActionIdsByOperation.Remove(command.OperationId);
				_busyActionIds.Remove(actionId);
				_view?.SetActionCommandBusy(command.OperationId, false);
			}
		}

		private void OnEquipmentPurchaseSubmitted(ContentId equipmentId)
		{
			if (_equipmentPurchaseBusy
				|| !_session.HasState
				|| !_equipmentTradeHandlerProvider.TryGetHandler(out PcEquipmentTradeCommandHandler handler))
			{
				return;
			}

			_equipmentPurchaseBusy = true;
			_view?.SetEquipmentPurchasesBusy(true);
			_ = ExecuteEquipmentPurchaseAsync(handler, equipmentId);
		}

		private void OnSoftwarePurchaseSubmitted(ContentId softwareId)
		{
			if (_softwarePurchaseBusy)
			{
				return;
			}

			if (!_session.HasState
				|| !_softwarePurchaseHandlerProvider.TryGetHandler(out SoftwarePurchaseCommandHandler handler))
			{
				_view?.ShowSoftwarePurchaseError();
				return;
			}

			_softwarePurchaseBusy = true;
			_view?.SetSoftwarePurchasesBusy(true);
			_ = ExecuteSoftwarePurchaseAsync(handler, softwareId);
		}

		private async Task ExecuteEquipmentPurchaseAsync(PcEquipmentTradeCommandHandler handler, ContentId equipmentId)
		{
			try
			{
				PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
					PcEquipmentTradeKind.Purchase,
					equipmentId,
					Guid.NewGuid());
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
				ShowRoomResult(result);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_equipmentPurchaseBusy = false;
				_view?.SetEquipmentPurchasesBusy(false);
			}
		}

		private async Task ExecuteSoftwarePurchaseAsync(SoftwarePurchaseCommandHandler handler, ContentId softwareId)
		{
			try
			{
				SoftwarePurchaseCommand command = new SoftwarePurchaseCommand(softwareId, Guid.NewGuid());
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
				ShowRoomResult(result);
				_view?.ShowSoftwarePurchaseResult(result);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowSoftwarePurchaseError();
			}
			finally
			{
				_softwarePurchaseBusy = false;
				_view?.SetSoftwarePurchasesBusy(false);
			}
		}

		private void OnCoursePurchaseSubmitted(ContentId courseId)
		{
			if (_courseCommandBusy
				|| !_session.HasState
				|| !_coursePurchaseHandlerProvider.TryGetHandler(out CoursePurchaseCommandHandler handler))
			{
				return;
			}

			_courseCommandBusy = true;
			_view?.SetLearningCommandsBusy(true);
			_ = ExecuteCoursePurchaseAsync(handler, courseId);
		}

		private void OnCourseStudySubmitted(ContentId courseId)
		{
			if (_courseCommandBusy
				|| !_session.HasState
				|| !_courseStudyHandlerProvider.TryGetHandler(out CourseStudyCommandHandler handler))
			{
				return;
			}

			_courseCommandBusy = true;
			_view?.SetLearningCommandsBusy(true);
			_ = ExecuteCourseStudyAsync(handler, courseId);
		}

		private async Task ExecuteCoursePurchaseAsync(CoursePurchaseCommandHandler handler, ContentId courseId)
		{
			try
			{
				CoursePurchaseCommand command = new CoursePurchaseCommand(courseId, Guid.NewGuid());
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
				ShowRoomResult(result);
				_view?.ShowLearningCommandResult(courseId, result.CommandResult);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowLearningCommandError(courseId);
			}
			finally
			{
				_courseCommandBusy = false;
				_view?.SetLearningCommandsBusy(false);
			}
		}

		private async Task ExecuteCourseStudyAsync(CourseStudyCommandHandler handler, ContentId courseId)
		{
			try
			{
				CourseStudyCommand command = new CourseStudyCommand(courseId, Guid.NewGuid());
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
				ShowRoomResult(result);
				_view?.ShowLearningCommandResult(courseId, result.CommandResult);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowLearningCommandError(courseId);
			}
			finally
			{
				_courseCommandBusy = false;
				_view?.SetLearningCommandsBusy(false);
			}
		}

		private void OnPromotionSubmitted(ContentId targetRankId)
		{
			if (_promotionCommandBusy)
			{
				return;
			}

			if (!_session.HasState || !_promotionCommandHandlerProvider.TryGetHandler(out PromotionCommandHandler handler))
			{
				_view?.ShowPromotionCommandError();

				return;
			}

			_promotionCommandBusy = true;
			_view?.SetPromotionCommandBusy(true);
			_ = ExecutePromotionAsync(handler, targetRankId);
		}

		private async Task ExecutePromotionAsync(PromotionCommandHandler handler, ContentId targetRankId)
		{
			try
			{
				PromoteCareerCommand command = new PromoteCareerCommand(targetRankId, Guid.NewGuid());
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(
					_session,
					handler,
					command,
					CancellationToken.None);
				_view?.RefreshProjection();
				_view?.ShowPromotionCommandResult(result.CommandResult);

				if (result.HasSaveWarning)
				{
					string saveErrorKey = result.SaveStatus == SaveStatus.QuotaExceeded
						? "save.error.quota"
						: "save.error.failed";
					_notificationCenter.Post(new NotificationRequest(
						_localization.Get(saveErrorKey),
						NotificationKind.Warning,
						priority: 10));
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowPromotionCommandError();
			}
			finally
			{
				_promotionCommandBusy = false;
				_view?.SetPromotionCommandBusy(false);
			}
		}

		private void OnTournamentPlaySubmitted(TournamentPlayCommand command)
		{
			if (_tournamentCommandBusy)
			{
				return;
			}

			if (!_session.HasState
				|| !_tournamentPlayHandlerProvider.TryGetHandler(out TournamentPlayCommandHandler handler))
			{
				_view?.ShowTournamentCommandError();

				return;
			}

			_tournamentCommandBusy = true;
			_view?.SetTournamentCommandBusy(true);
			_ = ExecuteTournamentPlayAsync(handler, command);
		}

		private async Task ExecuteTournamentPlayAsync(TournamentPlayCommandHandler handler, TournamentPlayCommand command)
		{
			try
			{
				AutoSaveTournamentCommandResult result = await _autoSaveCommands.HandleAsync(
					_session,
					handler,
					command,
					CancellationToken.None);
				_view?.ShowTournamentCommandResult(result.PlayResult, command.IsPractice);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowTournamentCommandError();
			}
			finally
			{
				_tournamentCommandBusy = false;
				_view?.SetTournamentCommandBusy(false);
			}
		}

		private void OnPropertyActionSubmitted(PropertyPanelAction action)
		{
			if (_propertyCommandBusy || !_session.HasState)
			{
				return;
			}

			switch (action.Type)
			{
				case PropertyPanelActionType.ChangeHousing:
					if (_housingChangeHandlerProvider.TryGetHandler(out HousingChangeCommandHandler housingChangeHandler))
					{
						StartPropertyCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							housingChangeHandler,
							new ChangeHousingCommand(action.AssetId, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowPropertyCommandError();
					}

					break;
				case PropertyPanelActionType.PurchaseHousing:
					if (_housingPurchaseHandlerProvider.TryGetHandler(out HousingPurchaseCommandHandler housingPurchaseHandler))
					{
						StartPropertyCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							housingPurchaseHandler,
							new PurchaseHousingCommand(action.AssetId, true, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowPropertyCommandError();
					}

					break;
				case PropertyPanelActionType.SellHousing:
					if (_housingSaleHandlerProvider.TryGetHandler(out HousingSaleCommandHandler housingSaleHandler))
					{
						StartPropertyCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							housingSaleHandler,
							new SellHousingCommand(action.AssetId, true, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowPropertyCommandError();
					}

					break;
				case PropertyPanelActionType.PurchaseTransport:
					if (_transportTradeHandlerProvider.TryGetHandler(out TransportTradeCommandHandler transportPurchaseHandler))
					{
						StartPropertyCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							transportPurchaseHandler,
							new TransportTradeCommand(action.AssetId, TransportTradeAction.Purchase, true, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowPropertyCommandError();
					}

					break;
				case PropertyPanelActionType.SellTransport:
					if (_transportTradeHandlerProvider.TryGetHandler(out TransportTradeCommandHandler transportSaleHandler))
					{
						StartPropertyCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							transportSaleHandler,
							new TransportTradeCommand(action.AssetId, TransportTradeAction.Sell, true, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowPropertyCommandError();
					}

					break;
				default:
					_view?.ShowPropertyCommandError();
					break;
			}
		}

		private void OnBusinessActionSubmitted(BusinessPanelAction action)
		{
			if (_businessCommandBusy || !_session.HasState)
			{
				return;
			}

			switch (action.Type)
			{
				case BusinessPanelActionType.Purchase:
					if (_businessPurchaseHandlerProvider.TryGetHandler(out BusinessPurchaseCommandHandler purchaseHandler))
					{
						StartBusinessCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							purchaseHandler,
							new PurchaseBusinessCommand(action.BusinessId, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowBusinessCommandError();
					}

					break;
				case BusinessPanelActionType.Upgrade:
					if (_businessUpgradeHandlerProvider.TryGetHandler(out BusinessUpgradeCommandHandler upgradeHandler))
					{
						StartBusinessCommand(() => _autoSaveCommands.HandleAsync(
							_session,
							upgradeHandler,
							new UpgradeBusinessCommand(action.BusinessId, Guid.NewGuid()),
							CancellationToken.None));
					}
					else
					{
						_view?.ShowBusinessCommandError();
					}

					break;
				default:
					_view?.ShowBusinessCommandError();
					break;
			}
		}

		private void OnBankTransferSubmitted(BankTransferCommand command)
		{
			if (_bankCommandBusy || !_session.HasState || !_bankTransferHandlerProvider.TryGetHandler(out BankTransferCommandHandler handler))
			{
				return;
			}

			_bankCommandBusy = true;
			_ = ExecuteBankCommandAsync(handler, command);
		}

		private async Task ExecuteBankCommandAsync(BankTransferCommandHandler handler, BankTransferCommand command)
		{
			try
			{
				AutoSaveCommandResult result = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
				ShowRoomResult(result);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				_bankCommandBusy = false;
			}
		}

		private void StartBusinessCommand(Func<Task<AutoSaveCommandResult>> command)
		{
			_businessCommandBusy = true;
			_view?.SetBusinessCommandBusy(true);
			_ = ExecuteBusinessCommandAsync(command);
		}

		private async Task ExecuteBusinessCommandAsync(Func<Task<AutoSaveCommandResult>> command)
		{
			try
			{
				AutoSaveCommandResult result = await command();
				ShowRoomResult(result);
				_view?.ShowBusinessCommandResult(result.CommandResult);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowBusinessCommandError();
			}
			finally
			{
				_businessCommandBusy = false;
				_view?.SetBusinessCommandBusy(false);
			}
		}

		private void StartPropertyCommand(Func<Task<AutoSaveCommandResult>> command)
		{
			_propertyCommandBusy = true;
			_view?.SetPropertyCommandBusy(true);
			_ = ExecutePropertyCommandAsync(command);
		}

		private async Task ExecutePropertyCommandAsync(Func<Task<AutoSaveCommandResult>> command)
		{
			try
			{
				AutoSaveCommandResult result = await command();
				ShowRoomResult(result);
				_view?.ShowPropertyCommandResult(result.CommandResult);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_view?.ShowPropertyCommandError();
			}
			finally
			{
				_propertyCommandBusy = false;
				_view?.SetPropertyCommandBusy(false);
			}
		}

		private void OnDestroy()
		{
			_transitionVersion = checked(_transitionVersion + 1);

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
				_view.ActionSubmitted -= OnActionSubmitted;
				_view.PromotionSubmitted -= OnPromotionSubmitted;
				_view.CareerDisplayed -= OnCareerDisplayed;
				_view.GigSubmitted -= OnGigSubmitted;
				_view.MenuRequested -= OnMenuRequested;
				_view.EquipmentPurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
				_view.SoftwarePurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
				_view.CoursePurchaseSubmitted -= OnCoursePurchaseSubmitted;
				_view.CourseStudySubmitted -= OnCourseStudySubmitted;
				_view.TournamentPlaySubmitted -= OnTournamentPlaySubmitted;
				_view.PropertyActionSubmitted -= OnPropertyActionSubmitted;
				_view.BusinessActionSubmitted -= OnBusinessActionSubmitted;
				_view.BankTransferSubmitted -= OnBankTransferSubmitted;
			}

			if (_actionFeedback != null)
			{
				_actionFeedback.CommandHandled -= OnActionCommandHandled;
			}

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