using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CareerXP.Presentation
{
	public sealed class SessionActivityCommandController
	{
		private readonly GameSession _session;
		private readonly GameSessionProjectionQueryService _projectionQuery;
		private readonly AutoSaveCommandService _autoSave;
		private readonly ActionCommandFeedbackService _feedback;
		private readonly SessionActivityGate _gate;
		private readonly SessionCommandRunner _runner;
		private readonly IGameSessionCommandHandlerProvider<GigWorkCommandHandler> _gigWorkHandlers;
		private readonly IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler> _coursePurchaseHandlers;
		private readonly IGameSessionCommandHandlerProvider<CourseStudyCommandHandler> _courseStudyHandlers;
		private readonly HashSet<ContentId> _busyActionIds = new HashSet<ContentId>();
		private readonly Dictionary<Guid, ContentId> _busyActionIdsByOperation = new Dictionary<Guid, ContentId>();
		private SessionShellView _view;
		private RewardedOfferView _rewardedOffers;
		private CancellationToken _cancellationToken;
		private bool _gigCommandBusy;
		private bool _courseCommandBusy;

		public SessionActivityCommandController(
			GameSession session,
			GameSessionProjectionQueryService projectionQuery,
			AutoSaveCommandService autoSave,
			ActionCommandFeedbackService feedback,
			SessionActivityGate gate,
			SessionCommandRunner runner,
			IGameSessionCommandHandlerProvider<GigWorkCommandHandler> gigWorkHandlers,
			IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler> coursePurchaseHandlers,
			IGameSessionCommandHandlerProvider<CourseStudyCommandHandler> courseStudyHandlers
		)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_projectionQuery = projectionQuery ?? throw new ArgumentNullException(nameof(projectionQuery));
			_autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
			_feedback = feedback ?? throw new ArgumentNullException(nameof(feedback));
			_gate = gate ?? throw new ArgumentNullException(nameof(gate));
			_runner = runner ?? throw new ArgumentNullException(nameof(runner));
			_gigWorkHandlers = gigWorkHandlers ?? throw new ArgumentNullException(nameof(gigWorkHandlers));
			_coursePurchaseHandlers = coursePurchaseHandlers ?? throw new ArgumentNullException(nameof(coursePurchaseHandlers));
			_courseStudyHandlers = courseStudyHandlers ?? throw new ArgumentNullException(nameof(courseStudyHandlers));
		}

		public void Attach(SessionShellView view, RewardedOfferView rewardedOffers, CancellationToken cancellationToken)
		{
			if (_view != null)
			{
				throw new InvalidOperationException("Activity commands are already attached to a view");
			}

			_view = view ?? throw new ArgumentNullException(nameof(view));
			_rewardedOffers = rewardedOffers ?? throw new ArgumentNullException(nameof(rewardedOffers));
			_cancellationToken = cancellationToken;
			_view.Commands.ActionSubmitted += OnActionSubmitted;
			_view.Commands.GigSubmitted += OnGigSubmitted;
			_view.Commands.CoursePurchaseSubmitted += OnCoursePurchaseSubmitted;
			_view.Commands.CourseStudySubmitted += OnCourseStudySubmitted;
			_feedback.CommandHandled += OnActionCommandHandled;
		}

		public void Detach()
		{
			if (_view == null)
			{
				return;
			}

			_view.Commands.ActionSubmitted -= OnActionSubmitted;
			_view.Commands.GigSubmitted -= OnGigSubmitted;
			_view.Commands.CoursePurchaseSubmitted -= OnCoursePurchaseSubmitted;
			_view.Commands.CourseStudySubmitted -= OnCourseStudySubmitted;
			_feedback.CommandHandled -= OnActionCommandHandled;
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			if (!_session.HasState)
			{
				_view.Commands.SetActionCommandBusy(command.OperationId, false);

				return;
			}

			if (_busyActionIdsByOperation.ContainsKey(command.OperationId))
			{
				return;
			}

			if (_gate.IsBlocked() || !_busyActionIds.Add(command.ActionId))
			{
				_view.Commands.SetActionCommandBusy(command.OperationId, false);

				return;
			}

			_busyActionIdsByOperation.Add(command.OperationId, command.ActionId);
			_view.Commands.SetActionCommandBusy(command.OperationId, true);

			if (command.DurationMinutes > 0
				&& _projectionQuery.TryGetProjection(out GameSessionProjection projection)
				&& ActivityLookup.TryFindAction(projection, command.ActionId, out string nameKey))
			{
				_gate.Start(
					nameKey,
					command.DurationMinutes,
					() => _ = _feedback.ExecuteAsync(command, _cancellationToken),
					() => OnActionCommandHandled(command));

				return;
			}

			_ = _feedback.ExecuteAsync(command, _cancellationToken);
		}

		private void OnActionCommandHandled(PerformActionCommand command)
		{
			if (_busyActionIdsByOperation.TryGetValue(command.OperationId, out ContentId actionId)
				&& actionId == command.ActionId)
			{
				_busyActionIdsByOperation.Remove(command.OperationId);
				_busyActionIds.Remove(actionId);
				_view.Commands.SetActionCommandBusy(command.OperationId, false);
			}
		}

		private void OnGigSubmitted(ContentId gigId)
		{
			if (_gigCommandBusy
				|| !_session.HasState
				|| !_gigWorkHandlers.TryGetHandler(out GigWorkCommandHandler handler)
				|| _gate.IsBlocked())
			{
				return;
			}

			_gigCommandBusy = true;
			_view.Commands.SetGigCommandBusy(true);

			if (_projectionQuery.TryGetProjection(out GameSessionProjection projection)
				&& ActivityLookup.TryFindGig(projection, gigId, out string nameKey, out int minutes))
			{
				_gate.Start(nameKey, minutes, () => _ = ExecuteGigAsync(handler, gigId), ReleaseGigCommand);

				return;
			}

			_ = ExecuteGigAsync(handler, gigId);
		}

		private async Task ExecuteGigAsync(GigWorkCommandHandler handler, ContentId gigId)
		{
			try
			{
				PerformGigCommand command = new PerformGigCommand(gigId, Guid.NewGuid());
				await _feedback.ExecuteGigAsync(handler, command, _cancellationToken);
				_rewardedOffers.OfferShiftBonus(command.OperationId);
			}
			finally
			{
				ReleaseGigCommand();
			}
		}

		private void ReleaseGigCommand()
		{
			_gigCommandBusy = false;
			_view.Commands.SetGigCommandBusy(false);
		}

		private void OnCoursePurchaseSubmitted(ContentId courseId)
		{
			if (_courseCommandBusy
				|| !_session.HasState
				|| !_coursePurchaseHandlers.TryGetHandler(out CoursePurchaseCommandHandler handler))
			{
				return;
			}

			LockCourseCommands();
			_ = ExecuteCourseCommandAsync(courseId, () => _autoSave.HandleAsync(
				_session,
				handler,
				new CoursePurchaseCommand(courseId, Guid.NewGuid()),
				CancellationToken.None));
		}

		private void OnCourseStudySubmitted(ContentId courseId)
		{
			if (_courseCommandBusy
				|| !_session.HasState
				|| !_courseStudyHandlers.TryGetHandler(out CourseStudyCommandHandler handler)
				|| _gate.IsBlocked())
			{
				return;
			}

			LockCourseCommands();

			if (_projectionQuery.TryGetProjection(out GameSessionProjection projection)
				&& ActivityLookup.TryFindStudy(projection, courseId, out string nameKey, out int minutes))
			{
				_gate.Start(nameKey, minutes, () => _ = ExecuteCourseStudyAsync(handler, courseId), ReleaseCourseCommands);

				return;
			}

			_ = ExecuteCourseStudyAsync(handler, courseId);
		}

		private Task ExecuteCourseStudyAsync(CourseStudyCommandHandler handler, ContentId courseId)
		{
			return ExecuteCourseCommandAsync(courseId, () => _autoSave.HandleAsync(
				_session,
				handler,
				new CourseStudyCommand(courseId, Guid.NewGuid()),
				CancellationToken.None));
		}

		private Task ExecuteCourseCommandAsync(ContentId courseId, Func<Task<AutoSaveCommandResult>> command)
		{
			return _runner.RunAsync(
				async () =>
				{
					AutoSaveCommandResult result = await command();
					_runner.ShowRoomResult(_view, result);

					if (!_view.IsRoomVisible)
					{
						_feedback.ShowUnpaidRentWarning(result.CommandResult);
					}

					_view.Commands.ShowLearningCommandResult(courseId, result.CommandResult);
				},
				() => _view.Commands.ShowLearningCommandError(courseId),
				ReleaseCourseCommands);
		}

		private void LockCourseCommands()
		{
			_courseCommandBusy = true;
			_view.Commands.SetLearningCommandsBusy(true);
		}

		private void ReleaseCourseCommands()
		{
			_courseCommandBusy = false;
			_view.Commands.SetLearningCommandsBusy(false);
		}
	}
}
