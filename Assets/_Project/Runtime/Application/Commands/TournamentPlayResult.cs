namespace CareerXP
{
	public readonly struct TournamentPlayResult
	{
		internal TournamentPlayResult(ContentId tournamentId, CommandResult commandResult, int correctAnswers, int questionCount, bool won)
		{
			TournamentId = tournamentId;
			CommandResult = commandResult;
			CorrectAnswers = correctAnswers;
			QuestionCount = questionCount;
			Won = won;
		}

		public ContentId TournamentId { get; }

		public CommandResult CommandResult { get; }

		public int CorrectAnswers { get; }

		public int QuestionCount { get; }

		public bool Won { get; }

		public bool Succeeded
		{
			get { return CommandResult.Succeeded; }
		}

		public bool IsReplay
		{
			get { return CommandResult.IsReplay; }
		}

		internal TournamentPlayResult AsReplay()
		{
			return new TournamentPlayResult(TournamentId, CommandResult.AsReplay(), CorrectAnswers, QuestionCount, Won);
		}
	}
}