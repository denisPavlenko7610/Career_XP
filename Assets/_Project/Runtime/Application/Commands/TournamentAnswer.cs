namespace CareerXP
{
	public readonly struct TournamentAnswer
	{
		public TournamentAnswer(ContentId questionId, int selectedOptionIndex)
		{
			QuestionId = questionId;
			SelectedOptionIndex = selectedOptionIndex;
		}

		public ContentId QuestionId { get; }

		public int SelectedOptionIndex { get; }
	}
}