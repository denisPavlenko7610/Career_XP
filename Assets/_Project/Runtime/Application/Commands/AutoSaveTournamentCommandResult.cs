namespace CareerXP
{
	public readonly struct AutoSaveTournamentCommandResult
	{
		internal AutoSaveTournamentCommandResult(TournamentPlayResult playResult, SaveStatus? saveStatus)
		{
			PlayResult = playResult;
			SaveStatus = saveStatus;
		}

		public TournamentPlayResult PlayResult { get; }

		public SaveStatus? SaveStatus { get; }

		public bool HasSaveWarning
		{
			get { return PlayResult.Succeeded && SaveStatus.HasValue && SaveStatus.Value != CareerXP.SaveStatus.Succeeded; }
		}
	}
}