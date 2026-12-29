using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class LearningProjectionQueryTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string gameDataRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(gameDataRoot, path), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor = 200000)
		{
			SoftwareState software = new SoftwareState(catalog.Software);
			CourseState courses = new CourseState(catalog.Courses);

			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				software: software,
				courses: courses);
		}

		private static LearningCourseProjection FindCourse(LearningProjection projection, string courseId)
		{
			ContentId id = ContentId.Create(courseId);

			foreach (LearningCourseProjection course in projection.Courses)
			{
				if (course.Id == id)
				{
					return course;
				}
			}

			throw new InvalidOperationException("Learning projection is missing course " + courseId);
		}

		private static LearningCourseProjection CreateCourseProjection(
			CourseDefinition course,
			string prerequisiteNameKey,
			bool isPurchased,
			bool isCompleted,
			int remainingMinutes,
			bool canPurchase,
			IEnumerable<string> requiredRankNameKeys)
		{
			ConstructorInfo constructor = typeof(LearningCourseProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(CourseDefinition),
					typeof(string),
					typeof(bool),
					typeof(bool),
					typeof(int),
					typeof(bool),
					typeof(IEnumerable<string>)
				},
				null);
			Assert.IsNotNull(constructor, "LearningCourseProjection constructor was not found");

			return (LearningCourseProjection)constructor.Invoke(new object[]
			{
				course,
				prerequisiteNameKey,
				isPurchased,
				isCompleted,
				remainingMinutes,
				canPurchase,
				requiredRankNameKeys
			});
		}

		private static TException AssertCourseProjectionConstructorThrows<TException>(
			CourseDefinition course,
			string prerequisiteNameKey,
			bool isPurchased,
			bool isCompleted,
			int remainingMinutes,
			bool canPurchase,
			IEnumerable<string> requiredRankNameKeys)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateCourseProjection(
					course,
					prerequisiteNameKey,
					isPurchased,
					isCompleted,
					remainingMinutes,
					canPurchase,
					requiredRankNameKeys));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void LearningCourseProjection_NullCourse_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertCourseProjectionConstructorThrows<ArgumentNullException>(
				null,
				null,
				false,
				false,
				0,
				false,
				new string[0]);

			Assert.AreEqual("course", exception.ParamName);
		}

		[Test]
		public void LearningCourseProjection_NegativeRemainingMinutes_ThrowsArgumentOutOfRangeException()
		{
			CourseDefinition course = LoadCatalog().Courses.Get(ContentId.Create("classic.course.csharp"));
			ArgumentOutOfRangeException exception = AssertCourseProjectionConstructorThrows<ArgumentOutOfRangeException>(
				course,
				null,
				false,
				false,
				-1,
				false,
				new string[0]);

			Assert.AreEqual("remainingMinutes", exception.ParamName);
		}

		[Test]
		public void LearningCourseProjection_RemainingMinutesAboveDuration_ThrowsArgumentOutOfRangeException()
		{
			CourseDefinition course = LoadCatalog().Courses.Get(ContentId.Create("classic.course.csharp"));
			ArgumentOutOfRangeException exception = AssertCourseProjectionConstructorThrows<ArgumentOutOfRangeException>(
				course,
				null,
				false,
				false,
				course.DurationMinutes + 1,
				false,
				new string[0]);

			Assert.AreEqual("remainingMinutes", exception.ParamName);
		}

		[Test]
		public void LearningCourseProjection_NullRequiredRankNameKeys_ThrowsArgumentNullException()
		{
			CourseDefinition course = LoadCatalog().Courses.Get(ContentId.Create("classic.course.csharp"));
			ArgumentNullException exception = AssertCourseProjectionConstructorThrows<ArgumentNullException>(
				course,
				null,
				false,
				false,
				course.DurationMinutes,
				false,
				null);

			Assert.AreEqual("requiredRankNameKeys", exception.ParamName);
		}

		[Test]
		public void LearningCourseProjection_ValidArguments_CopiesRankRequirementsAndProjectsValues()
		{
			CourseDefinition course = LoadCatalog().Courses.Get(ContentId.Create("classic.course.csharp"));
			List<string> requiredRankNameKeys = new List<string> { "rank.programmer", "rank.senior" };
			LearningCourseProjection projection = CreateCourseProjection(
				course,
				"course.prerequisite.name",
				true,
				false,
				course.DurationMinutes,
				false,
				requiredRankNameKeys);

			Assert.AreEqual(course.Id, projection.Id);
			Assert.AreEqual(course.NameKey, projection.NameKey);
			Assert.AreEqual(course.CostMinor, projection.CostMinor);
			Assert.AreEqual(course.DurationMinutes, projection.DurationMinutes);
			Assert.AreEqual(course.RewardXp, projection.RewardXp);
			Assert.AreEqual("course.prerequisite.name", projection.PrerequisiteNameKey);
			Assert.IsTrue(projection.IsPurchased);
			Assert.IsFalse(projection.IsCompleted);
			Assert.AreEqual(course.DurationMinutes, projection.RemainingMinutes);
			Assert.IsFalse(projection.CanPurchase);
			Assert.AreEqual(Math.Min(course.BlockMinutes, course.DurationMinutes), projection.NextBlockMinutes);
			Assert.IsTrue(projection.CanStudy);
			Assert.AreEqual(2, projection.RequiredRankNameKeys.Count);
			Assert.AreEqual("rank.programmer", projection.RequiredRankNameKeys[0]);
			Assert.Throws<NotSupportedException>(() => ((IList<string>)projection.RequiredRankNameKeys).Add("rank.lead"));

			requiredRankNameKeys.Clear();

			Assert.AreEqual(2, projection.RequiredRankNameKeys.Count);
		}

		[Test]
		public void LearningCourseProjection_RemainingMinutesAtBoundaries_AcceptsZeroAndDuration()
		{
			CourseDefinition course = LoadCatalog().Courses.Get(ContentId.Create("classic.course.csharp"));
			LearningCourseProjection zeroRemaining = CreateCourseProjection(
				course,
				null,
				false,
				false,
				0,
				true,
				new string[0]);
			LearningCourseProjection fullRemaining = CreateCourseProjection(
				course,
				null,
				true,
				false,
				course.DurationMinutes,
				false,
				new string[0]);

			Assert.AreEqual(0, zeroRemaining.RemainingMinutes);
			Assert.AreEqual(0, zeroRemaining.NextBlockMinutes);
			Assert.IsFalse(zeroRemaining.CanStudy);
			Assert.AreEqual(course.DurationMinutes, fullRemaining.RemainingMinutes);
			Assert.AreEqual(Math.Min(course.BlockMinutes, course.DurationMinutes), fullRemaining.NextBlockMinutes);
			Assert.IsTrue(fullRemaining.CanStudy);
		}

		[Test]
		public void LearningProjectionQueryService_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new LearningProjectionQueryService(null, catalog.Education, catalog.Courses, catalog.Ranks));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void LearningProjectionQueryService_NullEducation_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new LearningProjectionQueryService(state, null, catalog.Courses, catalog.Ranks));

			Assert.AreEqual("education", exception.ParamName);
		}

		[Test]
		public void LearningProjectionQueryService_NullCourses_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new LearningProjectionQueryService(state, catalog.Education, null, catalog.Ranks));

			Assert.AreEqual("courses", exception.ParamName);
		}

		[Test]
		public void LearningProjectionQueryService_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog);
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new LearningProjectionQueryService(state, catalog.Education, catalog.Courses, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}

		[Test]
		public void GetProjection_StartingStateListsCatalogAndRankRequirementsWithoutMutation()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog);
			long startingMoneyMinor = state.Character.MoneyMinor;
			long startingMinute = state.Clock.TotalMinutes;
			LearningProjectionQueryService query = new LearningProjectionQueryService(
				state,
				catalog.Education,
				catalog.Courses,
				catalog.Ranks);

			LearningProjection projection = query.GetProjection();

			Assert.AreEqual(4, projection.EducationLevels.Count);
			Assert.AreEqual(15, projection.Courses.Count);
			Assert.AreEqual(1, projection.EducationLevels[0].Level);
			Assert.IsTrue(projection.EducationLevels[0].IsStarting);
			Assert.AreEqual(4, projection.EducationLevels[3].Level);
			LearningCourseProjection basics = FindCourse(projection, "classic.course.basics");
			Assert.IsFalse(basics.IsPurchased);
			Assert.IsFalse(basics.IsCompleted);
			Assert.IsTrue(basics.CanPurchase);
			Assert.IsFalse(basics.CanStudy);
			Assert.Greater(basics.RequiredRankNameKeys.Count, 0);
			Assert.AreEqual(startingMoneyMinor, state.Character.MoneyMinor);
			Assert.AreEqual(startingMinute, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Courses.OwnedCount);
			Assert.Throws<NotSupportedException>(() => ((IList<LearningCourseProjection>)projection.Courses).Clear());
		}

		[Test]
		public void GetProjection_InsufficientFundsCourseCannotBePurchased()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 0);
			LearningProjectionQueryService query = new LearningProjectionQueryService(
				state,
				catalog.Education,
				catalog.Courses,
				catalog.Ranks);

			LearningCourseProjection course = FindCourse(query.GetProjection(), "classic.course.csharp");

			Assert.IsFalse(course.IsPurchased);
			Assert.IsFalse(course.CanPurchase);
			Assert.IsFalse(course.CanStudy);
			Assert.AreEqual(course.DurationMinutes, course.RemainingMinutes);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void GetProjection_ProgressAndCompletionBoundaryAreVisible()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog);
			CourseDefinition definition = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			CoursePurchaseResult purchase = state.Courses.Purchase(
				definition.Id,
				state.Character.Wallet,
				out long moneyDeltaMinor);

			Assert.AreEqual(CoursePurchaseResult.Purchased, purchase);
			Assert.AreEqual(-definition.CostMinor, moneyDeltaMinor);
			state.Courses.ConsumeStudyMinutes(definition.Id, definition.DurationMinutes - definition.BlockMinutes);
			LearningProjectionQueryService query = new LearningProjectionQueryService(
				state,
				catalog.Education,
				catalog.Courses,
				catalog.Ranks);

			LearningCourseProjection inProgress = FindCourse(query.GetProjection(), definition.Id.Value);

			Assert.IsTrue(inProgress.IsPurchased);
			Assert.IsFalse(inProgress.IsCompleted);
			Assert.IsTrue(inProgress.CanStudy);
			Assert.AreEqual(definition.BlockMinutes, inProgress.RemainingMinutes);
			Assert.AreEqual(definition.DurationMinutes - definition.BlockMinutes, definition.DurationMinutes - inProgress.RemainingMinutes);

			state.Courses.ConsumeStudyMinutes(definition.Id, definition.BlockMinutes);
			state.Career.RecordCourseCompletion(definition.Id);
			LearningCourseProjection completed = FindCourse(query.GetProjection(), definition.Id.Value);

			Assert.IsTrue(completed.IsPurchased);
			Assert.IsTrue(completed.IsCompleted);
			Assert.IsFalse(completed.CanPurchase);
			Assert.IsFalse(completed.CanStudy);
			Assert.AreEqual(0, completed.RemainingMinutes);
			Assert.Greater(completed.RequiredRankNameKeys.Count, 0);
		}

		[Test]
		public void TryGetProjection_WithClassicCatalog_IncludesLearningCatalog()
		{
			ClassicCatalog catalog = LoadCatalog();
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(catalog), 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalog);

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.IsNotNull(projection.Learning);
				Assert.AreEqual(4, projection.Learning.EducationLevels.Count);
				Assert.AreEqual(15, projection.Learning.Courses.Count);
			}
		}
	}
}