using System;

namespace CareerXP
{
	public sealed class CoursePurchaseCommandHandler : ISessionCommandHandler<CoursePurchaseCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CourseDefinition> _courses;
		private readonly OperationLedger _ledger;

		public CoursePurchaseCommandHandler(
			GameState state,
			ContentCatalog<CourseDefinition> courses,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_courses = courses ?? throw new ArgumentNullException(nameof(courses));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<CoursePurchaseCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(CoursePurchaseCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.CourseId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.CourseId);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			if (_state.FinancialJournal.ContainsOperationId(command.OperationId))
			{
				return CommandResult.Success(_state.Clock.TotalMinutes).AsReplay();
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

		private CommandResult Process(CoursePurchaseCommand command)
		{
			if (_state.Courses == null || !_courses.TryGet(command.CourseId, out CourseDefinition course))
			{
				return Refuse(CommandStatus.UnknownCourse, command.CourseId);
			}

			CoursePurchaseResult purchaseResult = _state.Courses.Purchase(course.Id, _state.Character.Wallet, out long moneyDeltaMinor);

			if (purchaseResult != CoursePurchaseResult.Purchased)
			{
				return Refuse(ToCommandStatus(purchaseResult), course.Id);
			}

			if (moneyDeltaMinor != 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Expense,
					course.NameKey,
					_state.Clock.TotalMinutes,
					-moneyDeltaMinor,
					moneyDeltaMinor,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, "course.purchase." + course.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "course", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}

		private static CommandStatus ToCommandStatus(CoursePurchaseResult result)
		{
			switch (result)
			{
				case CoursePurchaseResult.AlreadyOwned:
					return CommandStatus.CourseAlreadyOwned;
				case CoursePurchaseResult.InsufficientFunds:
					return CommandStatus.InsufficientFunds;
				case CoursePurchaseResult.UnknownCourse:
					return CommandStatus.UnknownCourse;
				default:
					throw new ArgumentOutOfRangeException(nameof(result), result, "Unsupported course purchase result");
			}
		}
	}
}