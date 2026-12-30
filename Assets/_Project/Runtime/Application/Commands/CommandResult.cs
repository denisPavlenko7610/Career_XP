namespace CareerXP
{
	public readonly struct CommandResult
	{
		private CommandResult(
			CommandStatus status,
			RequirementFailure failure,
			ContentId reference,
			long minuteAfter,
			long moneyDeltaMinor,
			long xpDelta,
			UnpaidRentEvent? unpaidRent,
			bool isReplay = false
		)
		{
			IsReplay = isReplay;
			Status = status;
			Failure = failure;
			Reference = reference;
			MinuteAfter = minuteAfter;
			MoneyDeltaMinor = moneyDeltaMinor;
			XpDelta = xpDelta;
			UnpaidRent = unpaidRent;
		}

		public CommandStatus Status { get; }

		public RequirementFailure Failure { get; }

		public ContentId Reference { get; }

		public long MinuteAfter { get; }

		public long MoneyDeltaMinor { get; }

		public long XpDelta { get; }

		public UnpaidRentEvent? UnpaidRent { get; }

		public bool IsReplay { get; }

		public bool Succeeded
		{
			get { return Status == CommandStatus.Succeeded; }
		}

		public static CommandResult Success(
			long minuteAfter,
			long moneyDeltaMinor = 0,
			long xpDelta = 0,
			UnpaidRentEvent? unpaidRent = null)
		{
			return new CommandResult(
				CommandStatus.Succeeded,
				RequirementFailure.None,
				default,
				minuteAfter,
				moneyDeltaMinor,
				xpDelta,
				unpaidRent);
		}

		public static CommandResult Refused(CommandStatus status, RequirementFailure failure, ContentId reference, long minute)
		{
			return new CommandResult(status, failure, reference, minute, 0, 0, null);
		}

		public CommandResult AsReplay()
		{
			return new CommandResult(Status, Failure, Reference, MinuteAfter, MoneyDeltaMinor, XpDelta, UnpaidRent, true);
		}

		public override string ToString()
		{
			return Succeeded ? "Succeeded" : Status + (Failure == RequirementFailure.None ? string.Empty : "/" + Failure);
		}
	}
}
