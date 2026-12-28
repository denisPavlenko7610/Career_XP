namespace CareerXP
{
	public readonly struct WorldChoiceCommand
	{
		public WorldChoiceCommand(ContentId choiceId, int optionIndex)
		{
			ChoiceId = choiceId;
			OptionIndex = optionIndex;
		}

		public ContentId ChoiceId { get; }

		public int OptionIndex { get; }
	}
}
