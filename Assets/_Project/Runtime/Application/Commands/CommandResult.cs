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
		}

		public CommandStatus Status { get; }

		public RequirementFailure Failure { get; }

		public ContentId Reference { get; }

		public long MinuteAfter { get; }

		public long MoneyDeltaMinor { get; }

		public long XpDelta { get; }

		public bool IsReplay { get; }

		public bool Succeeded
		{
			get { return Status == CommandStatus.Succeeded; }
		}

		public static CommandResult Success(long minuteAfter, long moneyDeltaMinor = 0, long xpDelta = 0)
		{
			return new CommandResult(CommandStatus.Succeeded, RequirementFailure.None, default, minuteAfter, moneyDeltaMinor, xpDelta);
		}

		public static CommandResult Refused(CommandStatus status, RequirementFailure failure, ContentId reference, long minute)
		{
			return new CommandResult(status, failure, reference, minute, 0, 0);
		}

		public CommandResult AsReplay()
		{
			return new CommandResult(Status, Failure, Reference, MinuteAfter, MoneyDeltaMinor, XpDelta, true);
		}

		public override string ToString()
		{
			return Succeeded ? "Succeeded" : Status + (Failure == RequirementFailure.None ? string.Empty : "/" + Failure);
		}
	}
}
