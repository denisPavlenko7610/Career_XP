using System;
using System.Threading;
using System.Threading.Tasks;
using RD.DependencyInjection;
using RD.Localization;
using RD.Notifications;
using RD.Settings;
using UnityEngine;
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
		private IGameSessionPcEquipmentTradeCommandHandlerProvider _equipmentTradeHandlerProvider;
		private IGameSessionSoftwarePurchaseCommandHandlerProvider _softwarePurchaseHandlerProvider;
		private IGameSessionCoursePurchaseCommandHandlerProvider _coursePurchaseHandlerProvider;
		private IGameSessionCourseStudyCommandHandlerProvider _courseStudyHandlerProvider;
		private IGameSessionTournamentPlayCommandHandlerProvider _tournamentPlayHandlerProvider;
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
		private int _transitionVersion;
		private bool _equipmentPurchaseBusy;
		private bool _softwarePurchaseBusy;
		private bool _courseCommandBusy;
		private bool _tournamentCommandBusy;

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
			IGameSessionPcEquipmentTradeCommandHandlerProvider equipmentTradeHandlerProvider,
			IGameSessionSoftwarePurchaseCommandHandlerProvider softwarePurchaseHandlerProvider,
			IGameSessionCoursePurchaseCommandHandlerProvider coursePurchaseHandlerProvider,
			IGameSessionCourseStudyCommandHandlerProvider courseStudyHandlerProvider,
			IGameSessionTournamentPlayCommandHandlerProvider tournamentPlayHandlerProvider,
			AutoSaveCommandService autoSaveCommands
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
			_equipmentTradeHandlerProvider = equipmentTradeHandlerProvider ?? throw new ArgumentNullException(nameof(equipmentTradeHandlerProvider));
			_softwarePurchaseHandlerProvider = softwarePurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(softwarePurchaseHandlerProvider));
			_coursePurchaseHandlerProvider = coursePurchaseHandlerProvider ?? throw new ArgumentNullException(nameof(coursePurchaseHandlerProvider));
			_courseStudyHandlerProvider = courseStudyHandlerProvider ?? throw new ArgumentNullException(nameof(courseStudyHandlerProvider));
			_tournamentPlayHandlerProvider = tournamentPlayHandlerProvider ?? throw new ArgumentNullException(nameof(tournamentPlayHandlerProvider));
			_autoSaveCommands = autoSaveCommands ?? throw new ArgumentNullException(nameof(autoSaveCommands));
		}

		private void Start()
		{
			_ = _localization.SetLocaleAsync(_settings.Get(UserPreferenceKeys.Locale));
			UIDocument document = GetComponent<UIDocument>();
			_menuView = new SessionMenuView(document.rootVisualElement, _localization, _settings);
			_view = new SessionShellView(
				document.rootVisualElement,
				_localization,
				_navigatorFactory,
				_projectionQuery,
				_notificationCenter,
				_notificationAssets,
				_notificationStack);
			_view.ActionSubmitted += OnActionSubmitted;
			_view.EquipmentPurchaseSubmitted += OnEquipmentPurchaseSubmitted;
			_view.SoftwarePurchaseSubmitted += OnSoftwarePurchaseSubmitted;
			_view.CoursePurchaseSubmitted += OnCoursePurchaseSubmitted;
			_view.CourseStudySubmitted += OnCourseStudySubmitted;
			_view.TournamentPlaySubmitted += OnTournamentPlaySubmitted;
			_actionFeedback.CommandHandled += OnActionCommandHandled;
			_screenLifecycle = new SessionScreenLifecycle(_session);
			_screenLifecycle.StateChanged += OnSessionStateChanged;
			_screenLifecycle.Attach();
			_lifetimeCancellation = new CancellationTokenSource();
			_menuView.ContinueRequested += OnContinueRequested;
			_menuView.NewGameRequested += OnNewGameRequested;
			_menuView.ResetConfirmed += OnResetConfirmed;
			_view.RefreshProjection();
			_ = RefreshContinueStatusAsync();
		}

		private void OnSessionStateChanged()
		{
			_view?.RefreshProjection();
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			if (_lifetimeCancellation != null)
			{
				_ = _actionFeedback.ExecuteAsync(command, _lifetimeCancellation.Token);
			}
		}

		private void OnActionCommandHandled()
		{
			_view?.SetActionsBusy(false);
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
			if (_softwarePurchaseBusy
				|| !_session.HasState
				|| !_softwarePurchaseHandlerProvider.TryGetHandler(out SoftwarePurchaseCommandHandler handler))
			{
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
				_ = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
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
				_ = await _autoSaveCommands.HandleAsync(_session, handler, command, CancellationToken.None);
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

		private void OnDestroy()
		{
			_transitionVersion = checked(_transitionVersion + 1);

			if (_lifetimeCancellation != null)
			{
				_lifetimeCancellation.Cancel();
				_lifetimeCancellation.Dispose();
				_lifetimeCancellation = null;
			}

			if (_view != null)
			{
				_view.ActionSubmitted -= OnActionSubmitted;
				_view.EquipmentPurchaseSubmitted -= OnEquipmentPurchaseSubmitted;
				_view.SoftwarePurchaseSubmitted -= OnSoftwarePurchaseSubmitted;
				_view.CoursePurchaseSubmitted -= OnCoursePurchaseSubmitted;
				_view.CourseStudySubmitted -= OnCourseStudySubmitted;
				_view.TournamentPlaySubmitted -= OnTournamentPlaySubmitted;
			}

			if (_actionFeedback != null)
			{
				_actionFeedback.CommandHandled -= OnActionCommandHandled;
			}

			if (_menuView != null)
			{
				_menuView.ContinueRequested -= OnContinueRequested;
				_menuView.NewGameRequested -= OnNewGameRequested;
				_menuView.ResetConfirmed -= OnResetConfirmed;
				_menuView.Dispose();
			}

			if (_screenLifecycle != null)
			{
				_screenLifecycle.StateChanged -= OnSessionStateChanged;
				_screenLifecycle.Dispose();
				_screenLifecycle = null;
			}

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

		private void OnResetConfirmed()
		{
			_ = RunTransitionAsync(() => _lifecycle.ResetAsync(true));
		}

		private async Awaitable RefreshContinueStatusAsync()
		{
			int version = _transitionVersion;
			SessionScreenLifecycle.RequestToken request = _screenLifecycle.CaptureRequest();

			try
			{
				SaveResult<GameSessionSaveData> result = await _savePort.LoadAsync(_lifetimeCancellation.Token);

				if (IsCurrentRequest(request, version))
				{
					_menuView?.SetContinueStatus(result.Status);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception)
			{
				if (IsCurrentRequest(request, version))
				{
					_menuView?.SetContinueStatus(SaveStatus.Failed);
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