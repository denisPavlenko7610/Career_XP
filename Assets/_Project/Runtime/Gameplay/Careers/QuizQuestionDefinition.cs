namespace CareerXP
{
	public sealed class QuizQuestionDefinition : IContentDefinition
	{
		public QuizQuestionDefinition(
			ContentId id,
			int difficulty,
			ContentId questionKey,
			ContentId optionAKey,
			ContentId optionBKey,
			ContentId optionCKey,
			int correctIndex,
			ContentId explanationKey)
		{
			Id = DefinitionGuard.Id(id);

			if (difficulty < 1 || difficulty > 3)
			{
				throw DefinitionGuard.Fail(id, "difficulty", "must be between 1 and 3");
			}

			Difficulty = difficulty;
			QuestionKey = Key(id, "questionKey", questionKey);
			OptionAKey = Key(id, "optionAKey", optionAKey);
			OptionBKey = Key(id, "optionBKey", optionBKey);
			OptionCKey = Key(id, "optionCKey", optionCKey);

			if (OptionAKey == OptionBKey || OptionAKey == OptionCKey || OptionBKey == OptionCKey)
			{
				throw DefinitionGuard.Fail(id, "options", "must have distinct localization keys");
			}

			if (correctIndex < 0 || correctIndex > 2)
			{
				throw DefinitionGuard.Fail(id, "correctIndex", "must be between 0 and 2");
			}

			CorrectIndex = correctIndex;
			ExplanationKey = Key(id, "explanationKey", explanationKey);
		}

		public ContentId Id { get; }

		public int Difficulty { get; }

		public ContentId QuestionKey { get; }

		public ContentId OptionAKey { get; }

		public ContentId OptionBKey { get; }

		public ContentId OptionCKey { get; }

		public int CorrectIndex { get; }

		public ContentId ExplanationKey { get; }

		private static ContentId Key(ContentId id, string field, ContentId key)
		{
			if (!key.IsValid)
			{
				throw DefinitionGuard.Fail(id, field, "is missing or invalid");
			}

			return key;
		}
	}
}