using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CourseStateTests
	{
		private static CourseDefinition CreateCourse(long costMinor = 100, int durationMinutes = 60)
		{
			return new CourseDefinition(
				ContentId.Create("test.course"),
				"test.course.name",
				costMinor,
				durationMinutes,
				0,
				null,
				30);
		}

		private static CourseState CreateState(CourseDefinition course)
		{
			return new CourseState(new ContentCatalog<CourseDefinition>(new[] { course }));
		}

		private static CourseState CreateOwnedState(CourseDefinition course)
		{
			CourseState state = CreateState(course);
			Wallet wallet = new Wallet(Money.FromCents(course.CostMinor));
			CoursePurchaseResult result = state.Purchase(course.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(CoursePurchaseResult.Purchased, result);
			Assert.AreEqual(-course.CostMinor, moneyDeltaMinor);

			return state;
		}

		[Test]
		public void Constructor_NullCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => new CourseState(null));

			Assert.AreEqual("catalog", exception.ParamName);
		}

		[Test]
		public void ConsumeStudyMinutes_UnownedCourse_ThrowsInvalidOperationException()
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateState(course);

			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
				() => state.ConsumeStudyMinutes(course.Id, 1));

			Assert.AreEqual("The course is not owned", exception.Message);
			Assert.AreEqual(0, state.OwnedCount);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void ConsumeStudyMinutes_NonPositiveMinutes_ThrowsArgumentOutOfRangeException(int minutes)
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateOwnedState(course);

			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => state.ConsumeStudyMinutes(course.Id, minutes));

			Assert.AreEqual("minutes", exception.ParamName);
			Assert.IsTrue(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(course.DurationMinutes, remainingMinutes);
		}

		[Test]
		public void ConsumeStudyMinutes_MoreThanRemaining_ThrowsArgumentOutOfRangeException()
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateOwnedState(course);

			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => state.ConsumeStudyMinutes(course.Id, course.DurationMinutes + 1));

			Assert.AreEqual("minutes", exception.ParamName);
			Assert.IsTrue(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(course.DurationMinutes, remainingMinutes);
		}

		[Test]
		public void ConsumeStudyMinutes_ExactRemainingMinutes_CompletesCourseProgress()
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateOwnedState(course);

			state.ConsumeStudyMinutes(course.Id, course.DurationMinutes);

			Assert.IsTrue(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(0, remainingMinutes);
		}

		[Test]
		public void Purchase_NullWallet_ThrowsArgumentNullException()
		{
			CourseState state = CreateState(CreateCourse());

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => state.Purchase(ContentId.Create("test.course"), null, out long moneyDeltaMinor));

			Assert.AreEqual("wallet", exception.ParamName);
		}

		[Test]
		public void Purchase_ExactFunds_PurchasesCourseAndSetsStudyTime()
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateState(course);
			Wallet wallet = new Wallet(Money.FromCents(course.CostMinor));

			CoursePurchaseResult result = state.Purchase(course.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(CoursePurchaseResult.Purchased, result);
			Assert.AreEqual(-course.CostMinor, moneyDeltaMinor);
			Assert.AreEqual(0, wallet.Balance.Cents);
			Assert.IsTrue(state.HasCourse(course.Id));
			Assert.IsTrue(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(course.DurationMinutes, remainingMinutes);
		}

		[Test]
		public void Purchase_OneCentShort_RefusesWithoutChangingState()
		{
			CourseDefinition course = CreateCourse();
			CourseState state = CreateState(course);
			Wallet wallet = new Wallet(Money.FromCents(course.CostMinor - 1));

			CoursePurchaseResult result = state.Purchase(course.Id, wallet, out long moneyDeltaMinor);

			Assert.AreEqual(CoursePurchaseResult.InsufficientFunds, result);
			Assert.AreEqual(0, moneyDeltaMinor);
			Assert.AreEqual(course.CostMinor - 1, wallet.Balance.Cents);
			Assert.IsFalse(state.HasCourse(course.Id));
			Assert.AreEqual(0, state.OwnedCount);
			Assert.IsFalse(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
		}
	}
}