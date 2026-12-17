namespace CareerXP
{
	public readonly struct ActionForecast
	{
		internal ActionForecast(CommandStatus status, RequirementFailure failure, GameSnapshot before, GameSnapshot after)
		{
			Status = status;
			Failure = failure;
			Before = before;
			After = after;
		}

		public CommandStatus Status { get; }

		public RequirementFailure Failure { get; }

		public GameSnapshot Before { get; }

		public GameSnapshot After { get; }

		public bool Succeeded
		{
			get { return Status == CommandStatus.Succeeded; }
		}
	}
}