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
			NotificationCenter notificationCenter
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

		private void OnDestroy()
		{
			_transitionVersion = checked(_transitionVersion + 1);

			if (_lifetimeCancellation != null)
			{
				_lifetimeCancellation.Cancel();
			}

			if (_view != null)
			{
				_view.ActionSubmitted -= OnActionSubmitted;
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
			finally
			{
				CancellationTokenSource cancellation = _lifetimeCancellation;
				_lifetimeCancellation = null;
				cancellation?.Dispose();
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