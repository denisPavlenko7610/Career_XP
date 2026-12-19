using System;
using System.Collections.Generic;

namespace CareerXP
{
	public static class TournamentQuestionGenerator
	{
		public const int QuestionCount = 5;

		public static IReadOnlyList<QuizQuestionDefinition> Generate(ContentCatalog<QuizQuestionDefinition> catalog, int difficulty, long seed)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (difficulty < 1 || difficulty > 3)
			{
				throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "difficulty must be between 1 and 3");
			}

			List<QuizQuestionDefinition> candidates = new List<QuizQuestionDefinition>();

			foreach (QuizQuestionDefinition question in catalog.All)
			{
				if (question.Difficulty == difficulty)
				{
					candidates.Add(question);
				}
			}

			if (candidates.Count < QuestionCount)
			{
				throw new InvalidOperationException("At least " + QuestionCount + " questions of difficulty " + difficulty + " are required");
			}

			candidates.Sort((left, right) => left.Id.CompareTo(right.Id));

			GameRandom random = GameRandom.FromSeed(seed);

			for (int index = 0; index < QuestionCount; index++)
			{
				int selectedIndex = random.Range(index, candidates.Count);
				QuizQuestionDefinition selectedQuestion = candidates[selectedIndex];
				candidates[selectedIndex] = candidates[index];
				candidates[index] = selectedQuestion;
			}

			return candidates.GetRange(0, QuestionCount).AsReadOnly();
		}
	}
}