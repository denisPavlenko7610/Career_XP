using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentQuestionGeneratorTests
	{
		private static QuizQuestionDefinition CreateQuestion(int number, int difficulty)
		{
			string id = "classic.quiz.sample." + number.ToString("D2");

			return new QuizQuestionDefinition(
				ContentId.Create(id),
				difficulty,
				ContentId.Create(id + ".question"),
				ContentId.Create(id + ".a"),
				ContentId.Create(id + ".b"),
				ContentId.Create(id + ".c"),
				number % 3,
				ContentId.Create(id + ".explanation"));
		}

		private static ContentCatalog<QuizQuestionDefinition> CreateCatalog(int questionCount, int difficulty)
		{
			List<QuizQuestionDefinition> questions = new List<QuizQuestionDefinition>();

			for (int index = 1; index <= questionCount; index++)
			{
				questions.Add(CreateQuestion(index, difficulty));
			}

			return new ContentCatalog<QuizQuestionDefinition>(questions);
		}

		[Test]
		public void Generate_SameSeed_ReturnsSameFiveUniqueQuestionsOfRequestedDifficulty()
		{
			List<QuizQuestionDefinition> questions = new List<QuizQuestionDefinition>();

			for (int index = 1; index <= 10; index++)
			{
				questions.Add(CreateQuestion(index, 2));
			}

			for (int index = 11; index <= 15; index++)
			{
				questions.Add(CreateQuestion(index, 1));
			}

			ContentCatalog<QuizQuestionDefinition> catalog = new ContentCatalog<QuizQuestionDefinition>(questions);
			IReadOnlyList<QuizQuestionDefinition> first = TournamentQuestionGenerator.Generate(catalog, 2, 12345);
			IReadOnlyList<QuizQuestionDefinition> second = TournamentQuestionGenerator.Generate(catalog, 2, 12345);
			HashSet<ContentId> selectedIds = new HashSet<ContentId>();

			Assert.AreEqual(TournamentQuestionGenerator.QuestionCount, first.Count);
			Assert.AreEqual(first.Count, second.Count);

			for (int index = 0; index < first.Count; index++)
			{
				Assert.AreEqual(first[index].Id, second[index].Id);
				Assert.AreEqual(2, first[index].Difficulty);
				Assert.IsTrue(selectedIds.Add(first[index].Id));
			}

			Assert.AreEqual(TournamentQuestionGenerator.QuestionCount, selectedIds.Count);
		}

		[Test]
		public void Generate_CatalogOrderChanges_ReturnsSameQuestions()
		{
			List<QuizQuestionDefinition> forward = new List<QuizQuestionDefinition>();
			List<QuizQuestionDefinition> reversed = new List<QuizQuestionDefinition>();

			for (int index = 1; index <= 10; index++)
			{
				forward.Add(CreateQuestion(index, 3));
			}

			for (int index = 10; index >= 1; index--)
			{
				reversed.Add(CreateQuestion(index, 3));
			}

			IReadOnlyList<QuizQuestionDefinition> first = TournamentQuestionGenerator.Generate(new ContentCatalog<QuizQuestionDefinition>(forward), 3, 99);
			IReadOnlyList<QuizQuestionDefinition> second = TournamentQuestionGenerator.Generate(new ContentCatalog<QuizQuestionDefinition>(reversed), 3, 99);

			for (int index = 0; index < first.Count; index++)
			{
				Assert.AreEqual(first[index].Id, second[index].Id);
			}
		}

		[Test]
		public void Generate_FewerThanFiveMatchingQuestions_Throws()
		{
			ContentCatalog<QuizQuestionDefinition> catalog = CreateCatalog(4, 1);

			Assert.Throws<InvalidOperationException>(() => TournamentQuestionGenerator.Generate(catalog, 1, 1));
		}

		[Test]
		public void Generate_ExactlyFiveMatchingQuestions_ReturnsAllCandidates()
		{
			ContentCatalog<QuizQuestionDefinition> catalog = CreateCatalog(5, 1);
			IReadOnlyList<QuizQuestionDefinition> selected = TournamentQuestionGenerator.Generate(catalog, 1, 7);
			HashSet<ContentId> selectedIds = new HashSet<ContentId>();

			Assert.AreEqual(TournamentQuestionGenerator.QuestionCount, selected.Count);

			foreach (QuizQuestionDefinition question in selected)
			{
				Assert.IsTrue(selectedIds.Add(question.Id));
			}

			Assert.AreEqual(5, selectedIds.Count);
		}

		[Test]
		public void Generate_InvalidDifficulty_Throws()
		{
			ContentCatalog<QuizQuestionDefinition> catalog = CreateCatalog(5, 1);

			Assert.Throws<ArgumentOutOfRangeException>(() => TournamentQuestionGenerator.Generate(catalog, 0, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => TournamentQuestionGenerator.Generate(catalog, 4, 1));
		}

		[Test]
		public void Generate_NullCatalog_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => TournamentQuestionGenerator.Generate(null, 1, 1));
		}

		[Test]
		public void QuizQuestionDefinition_DuplicateOptionKeys_Throws()
		{
			Assert.Throws<ArgumentException>(() => new QuizQuestionDefinition(
				ContentId.Create("classic.quiz.invalid"),
				1,
				ContentId.Create("classic.quiz.invalid.question"),
				ContentId.Create("classic.quiz.invalid.a"),
				ContentId.Create("classic.quiz.invalid.a"),
				ContentId.Create("classic.quiz.invalid.c"),
				0,
				ContentId.Create("classic.quiz.invalid.explanation")));
		}
	}
}