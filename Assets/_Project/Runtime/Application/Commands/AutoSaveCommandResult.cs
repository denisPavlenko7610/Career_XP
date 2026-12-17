namespace CareerXP
{
	public readonly struct AutoSaveCommandResult
	{
		internal AutoSaveCommandResult(CommandResult commandResult, SaveStatus? saveStatus)
		{
			CommandResult = commandResult;
			SaveStatus = saveStatus;
		}

		public CommandResult CommandResult { get; }

		public SaveStatus? SaveStatus { get; }

		public bool HasSaveWarning
		{
			get { return CommandResult.Succeeded && SaveStatus.HasValue && SaveStatus.Value != CareerXP.SaveStatus.Succeeded; }
		}
	}
}