using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentQuestionProjectionTests
	{
		private static TournamentQuestionProjection CreateProjection(QuizQuestionDefinition question)
		{
			ConstructorInfo constructor = typeof(TournamentQuestionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[] { typeof(QuizQuestionDefinition) },
				null);
			Assert.IsNotNull(constructor, "TournamentQuestionProjection constructor was not found");

			return (TournamentQuestionProjection)constructor.Invoke(new object[] { question });
		}

		[Test]
		public void Constructor_ValidQuestion_ProjectsQuestionAndOptionsInOrder()
		{
			ContentId questionId = ContentId.Create("classic.quiz.test.question");
			ContentId questionKey = ContentId.Create("classic.quiz.test.question.text");
			ContentId optionAKey = ContentId.Create("classic.quiz.test.option.a");
			ContentId optionBKey = ContentId.Create("classic.quiz.test.option.b");
			ContentId optionCKey = ContentId.Create("classic.quiz.test.option.c");
			QuizQuestionDefinition question = new QuizQuestionDefinition(
				questionId,
				1,
				questionKey,
				optionAKey,
				optionBKey,
				optionCKey,
				0,
				ContentId.Create("classic.quiz.test.explanation"));
			TournamentQuestionProjection projection = CreateProjection(question);

			Assert.AreEqual(questionId, projection.QuestionId);
			Assert.AreEqual(questionKey, projection.QuestionKey);
			Assert.AreEqual(3, projection.OptionKeys.Count);
			Assert.AreEqual(optionAKey, projection.OptionKeys[0]);
			Assert.AreEqual(optionBKey, projection.OptionKeys[1]);
			Assert.AreEqual(optionCKey, projection.OptionKeys[2]);
			Assert.Throws<NotSupportedException>(() => ((IList<ContentId>)projection.OptionKeys).Clear());
		}

		[Test]
		public void Constructor_MaxLengthContentIds_ProjectsBoundaryValues()
		{
			ContentId questionId = ContentId.Create(new string('a', ContentId.MaxLength));
			ContentId questionKey = ContentId.Create(new string('b', ContentId.MaxLength));
			ContentId optionAKey = ContentId.Create(new string('c', ContentId.MaxLength));
			ContentId optionBKey = ContentId.Create(new string('d', ContentId.MaxLength));
			ContentId optionCKey = ContentId.Create(new string('e', ContentId.MaxLength));
			QuizQuestionDefinition question = new QuizQuestionDefinition(
				questionId,
				3,
				questionKey,
				optionAKey,
				optionBKey,
				optionCKey,
				2,
				ContentId.Create(new string('f', ContentId.MaxLength)));
			TournamentQuestionProjection projection = CreateProjection(question);

			Assert.AreEqual(questionId, projection.QuestionId);
			Assert.AreEqual(questionKey, projection.QuestionKey);
			Assert.AreEqual(optionAKey, projection.OptionKeys[0]);
			Assert.AreEqual(optionBKey, projection.OptionKeys[1]);
			Assert.AreEqual(optionCKey, projection.OptionKeys[2]);
		}

		[Test]
		public void Constructor_NullQuestion_ThrowsArgumentNullException()
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(null));
			ArgumentNullException exception = invocationException.InnerException as ArgumentNullException;

			Assert.IsNotNull(exception);
			Assert.AreEqual("question", exception.ParamName);
		}
	}
}