using System;

namespace CareerXP
{
	public sealed class CourseStudyCommandHandler
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CourseDefinition> _courses;
		private readonly OperationLedger _ledger;

		public CourseStudyCommandHandler(
			GameState state,
			ContentCatalog<CourseDefinition> courses,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_courses = courses ?? throw new ArgumentNullException(nameof(courses));
			_ledger = ledger ?? new OperationLedger();
		}

		public bool IsBusy { get; private set; }

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(CourseStudyCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, RequirementFailure.None, command.CourseId);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, RequirementFailure.None, command.CourseId);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			IsBusy = true;

			try
			{
				CommandResult result = Process(command);
				_ledger.Record(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(CourseStudyCommand command)
		{
			if (_state.Courses == null || !_courses.TryGet(command.CourseId, out CourseDefinition course))
			{
				return Refuse(CommandStatus.UnknownCourse, RequirementFailure.None, command.CourseId);
			}

			if (!_state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes))
			{
				return Refuse(CommandStatus.CourseNotOwned, RequirementFailure.None, course.Id);
			}

			if (remainingMinutes == 0)
			{
				return Refuse(CommandStatus.CourseAlreadyComplete, RequirementFailure.None, course.Id);
			}

			int studyMinutes = Math.Min(course.BlockMinutes, remainingMinutes);
			int xpReward = CalculateXp(studyMinutes);
			int energyCost = CalculateEnergyCost(studyMinutes);
			bool isFinalBlock = studyMinutes == remainingMinutes;
			ActionDefinition action = CreateStudyAction(course, studyMinutes, xpReward, energyCost);
			RequirementResult actionRequirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);

			if (!actionRequirement.IsMet)
			{
				return Refuse(CommandStatus.RequirementNotMet, actionRequirement.Reason, course.Id);
			}

			GameStateSnapshot before = _state.Capture();

			try
			{
				GameStateSnapshot actionBefore = before;

				if (isFinalBlock && _state.Career.RecordCourseCompletion(course.Id))
				{
					int totalXpReward = checked(xpReward + course.RewardXp);
					action = CreateStudyAction(course, studyMinutes, totalXpReward, energyCost);
					actionBefore = _state.Capture();
				}

				GameStateSnapshot outcome = ActionOutcomeCalculator.Calculate(actionBefore, action, _state.Needs, _state.Clock.Calendar);
				_state.Restore(outcome);
				_state.Courses.ConsumeStudyMinutes(course.Id, studyMinutes);
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(before.Minute, course.Id.Value, CommandOutcome.Failed);

				throw;
			}

			_state.Log.Record(_state.Clock.TotalMinutes, "course.study." + course.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, 0, _state.Character.Xp - before.Character.Xp);
		}

		private static ActionDefinition CreateStudyAction(CourseDefinition course, int studyMinutes, int xpReward, int energyCost)
		{
			return new ActionDefinition(
				course.Id,
				course.NameKey,
				studyMinutes,
				0,
				new ActionRequirement(course.Id, 0, 0, null),
				new ActionEffect(course.Id, xpReward, -energyCost, 0),
				0,
				"course_study");
		}

		private CommandResult Refuse(CommandStatus status, RequirementFailure failure, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "course", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, failure, reference, minute);
		}

		private static int CalculateXp(int minutes)
		{
			decimal xp = Math.Round((decimal)minutes * 12 / GameCalendar.MinutesPerHour, 0, MidpointRounding.AwayFromZero);

			return (int)xp;
		}

		private static int CalculateEnergyCost(int minutes)
		{
			long energy = ((long)minutes * 5 + GameCalendar.MinutesPerHour - 1) / GameCalendar.MinutesPerHour;

			return (int)energy;
		}
	}
}