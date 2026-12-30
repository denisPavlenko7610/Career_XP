using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CourseStudyTests
	{
		private sealed class GameDataSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));
			}
		}

		private static ClassicCatalog LoadCatalog()
		{
			GameDataSource source = new GameDataSource();
			ClassicCatalogProvider provider = new ClassicCatalogProvider(source);
			provider.LoadAsync().GetAwaiter().GetResult();

			return provider.Catalog;
		}

		private static GameState CreateState(ClassicCatalog catalog, long moneyMinor, int energy = 85)
		{
			CourseState courses = new CourseState(catalog.Courses);
			SoftwareState software = new SoftwareState(catalog.Software);
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, energy, 480, StartingConfig.MaximumPcRating);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73, software: software, courses: courses);
		}

		private static void PurchaseCourse(GameState state, CourseDefinition course)
		{
			CoursePurchaseResult result = state.Courses.Purchase(course.Id, state.Character.Wallet, out long moneyDeltaMinor);

			Assert.AreEqual(CoursePurchaseResult.Purchased, result);
			Assert.AreEqual(-course.CostMinor, moneyDeltaMinor);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new CourseStudyCommandHandler(null, catalog.Courses));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullCourses_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(catalog, 100_000);

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => _ = new CourseStudyCommandHandler(state, null));

			Assert.AreEqual("courses", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_NullOwnedCourseIds_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new CourseSnapshot(null, null));

			Assert.AreEqual("ownedCourseIds", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_InvalidOwnedCourseId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(new[] { default(ContentId) }, null));

			Assert.AreEqual("ownedCourseIds", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_DuplicateOwnedCourseId_ThrowsArgumentException()
		{
			ContentId courseId = ContentId.Create("course.test");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(new[] { courseId, courseId }, null));

			Assert.AreEqual("ownedCourseIds", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_NullStudyProgressEntry_ThrowsArgumentException()
		{
			ContentId courseId = ContentId.Create("course.test");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(new[] { courseId }, new CourseProgressSnapshot[] { null }));

			Assert.AreEqual("studyProgress", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_StudyProgressForUnownedCourse_ThrowsArgumentException()
		{
			ContentId ownedCourseId = ContentId.Create("course.owned");
			ContentId unownedCourseId = ContentId.Create("course.unowned");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(
					new[] { ownedCourseId },
					new[] { new CourseProgressSnapshot(unownedCourseId, 30) }));

			Assert.AreEqual("studyProgress", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_DuplicateStudyProgressEntry_ThrowsArgumentException()
		{
			ContentId courseId = ContentId.Create("course.test");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(
					new[] { courseId },
					new[]
					{
						new CourseProgressSnapshot(courseId, 30),
						new CourseProgressSnapshot(courseId, 60)
					}));

			Assert.AreEqual("studyProgress", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_MissingStudyProgressEntry_ThrowsArgumentException()
		{
			ContentId firstCourseId = ContentId.Create("course.first");
			ContentId secondCourseId = ContentId.Create("course.second");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new CourseSnapshot(
					new[] { firstCourseId, secondCourseId },
					new[] { new CourseProgressSnapshot(firstCourseId, 30) }));

			Assert.AreEqual("studyProgress", exception.ParamName);
		}

		[Test]
		public void CourseSnapshot_EmptyOwnedCoursesWithoutStudyProgress_CreatesSnapshot()
		{
			CourseSnapshot snapshot = new CourseSnapshot(Array.Empty<ContentId>(), null);

			Assert.IsEmpty(snapshot.OwnedCourseIds);
			Assert.IsFalse(snapshot.HasStudyProgress);
			Assert.IsEmpty(snapshot.StudyProgress);
		}

		[Test]
		public void CourseSnapshot_CompleteStudyProgressAtZeroMinutes_CreatesSnapshot()
		{
			ContentId courseId = ContentId.Create("course.test");
			CourseProgressSnapshot progress = new CourseProgressSnapshot(courseId, 0);

			CourseSnapshot snapshot = new CourseSnapshot(new[] { courseId }, new[] { progress });

			Assert.AreEqual(1, snapshot.OwnedCourseIds.Count);
			Assert.IsTrue(snapshot.HasStudyProgress);
			Assert.AreSame(progress, snapshot.StudyProgress[0]);
			Assert.AreEqual(0, snapshot.StudyProgress[0].RemainingMinutes);
		}

		[Test]
		public void Handle_StudyBlockConsumesTimeEnergyAndAwardsOrdinaryXp()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);
			CourseStudyCommand command = new CourseStudyCommand(course.Id, Guid.NewGuid());

			CommandResult result = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(12, result.XpDelta);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(12, state.Character.Xp);
			Assert.AreEqual(80, state.Character.Energy);
			Assert.IsTrue(state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(180, remainingMinutes);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(12, state.Character.Xp);
		}

		[Test]
		public void Handle_StudyBlockWithUnpaidRent_ReportsShortfallOnce()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			long rentDueMinute = state.Clock.TotalMinutes + course.BlockMinutes;
			state.Housing.SetAddress(ContentId.Create("classic.housing.02"), 1, rentDueMinute);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);
			CourseStudyCommand command = new CourseStudyCommand(course.Id, Guid.NewGuid());

			CommandResult result = handler.Handle(command);
			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.IsTrue(result.UnpaidRent.HasValue);
			Assert.AreEqual(1, result.UnpaidRent.Value.ShortfallMinor);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
		}

		[Test]
		public void Handle_UnownedCourseRefusesWithoutChangingState()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.CourseNotOwned, result.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.IsFalse(state.Courses.HasCourse(course.Id));
		}

		[Test]
		public void Handle_InsufficientEnergyRefusesWithoutChangingProgress()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor, 4);
			PurchaseCourse(state, course);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Failure);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(4, state.Character.Energy);
			Assert.IsTrue(state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(course.DurationMinutes, remainingMinutes);
		}

		[Test]
		public void Handle_FinalBlockAwardsCourseRewardAndUnlocksPromotionOnlyOnce()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			state.Courses.Restore(new CourseSnapshot(
				new[] { course.Id },
				new[] { new CourseProgressSnapshot(course.Id, 30) }));
			CourseStudyCommandHandler studyHandler = new CourseStudyCommandHandler(state, catalog.Courses);
			CourseStudyCommand studyCommand = new CourseStudyCommand(course.Id, Guid.NewGuid());

			CommandResult studyResult = studyHandler.Handle(studyCommand);

			Assert.IsTrue(studyResult.Succeeded, studyResult.ToString());
			Assert.AreEqual(course.RewardXp + 6, studyResult.XpDelta);
			Assert.AreEqual(course.RewardXp + 6, state.Character.Xp);
			Assert.IsTrue(state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(0, remainingMinutes);
			CollectionAssert.Contains(state.Career.CompletedCourseIds, course.Id);

			ContentId nextRankId = ContentId.Create("test.rank.02");
			ContentCatalog<CareerRankDefinition> ranks = new ContentCatalog<CareerRankDefinition>(new[]
			{
				new CareerRankDefinition(ContentId.Create("classic.rank.01"), "test.rank.01.name", 1, 0, 0, 0, null, -100, 0),
				new CareerRankDefinition(nextRankId, "test.rank.02.name", 2, course.RewardXp + 6, 0, 0, course.Id, -100, 0)
			});
			PromotionCommandHandler promotionHandler = new PromotionCommandHandler(state, ranks);
			CommandResult promotionResult = promotionHandler.Handle(new PromoteCareerCommand(nextRankId, Guid.NewGuid()));

			Assert.IsTrue(promotionResult.Succeeded, promotionResult.ToString());
			Assert.AreEqual(nextRankId, state.Career.CurrentRankId);

			CommandResult repeat = studyHandler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.CourseAlreadyComplete, repeat.Status);
			Assert.AreEqual(course.RewardXp + 6, state.Character.Xp);
			CollectionAssert.AreEqual(new[] { course.Id }, state.Career.CompletedCourseIds);
		}

		[Test]
		public void Handle_FinalPartialBlockDoesNotExceedRemainingMinutes()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			state.Courses.Restore(new CourseSnapshot(
				new[] { course.Id },
				new[] { new CourseProgressSnapshot(course.Id, 30) }));
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));
			CommandResult repeat = handler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(course.RewardXp + 6, result.XpDelta);
			Assert.AreEqual(510, state.Clock.TotalMinutes);
			Assert.AreEqual(course.RewardXp + 6, state.Character.Xp);
			Assert.AreEqual(82, state.Character.Energy);
			Assert.IsTrue(state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(0, remainingMinutes);
			CollectionAssert.Contains(state.Career.CompletedCourseIds, course.Id);
			Assert.AreEqual(CommandStatus.CourseAlreadyComplete, repeat.Status);
			Assert.AreEqual(510, state.Clock.TotalMinutes);
		}

		[Test]
		public void Handle_FinalBlockWithInsufficientEnergyDoesNotAwardCompletion()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor, 2);
			PurchaseCourse(state, course);
			state.Courses.Restore(new CourseSnapshot(
				new[] { course.Id },
				new[] { new CourseProgressSnapshot(course.Id, 30) }));
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);

			CommandResult result = handler.Handle(new CourseStudyCommand(course.Id, Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.Status);
			Assert.AreEqual(RequirementFailure.EnergyTooLow, result.Failure);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(2, state.Character.Energy);
			Assert.IsTrue(state.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(30, remainingMinutes);
			CollectionAssert.DoesNotContain(state.Career.CompletedCourseIds, course.Id);
		}

		[Test]
		public void Restore_LegacyOwnedCourseStartsWithFullDuration()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			CourseState state = new CourseState(catalog.Courses);

			state.Restore(new CourseSnapshot(new[] { course.Id }));

			Assert.IsTrue(state.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
			Assert.AreEqual(course.DurationMinutes, remainingMinutes);
		}

		[Test]
		public async Task Handle_AutosavesProgressAndRestoresItAfterReload()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(new InMemorySavePort());
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);
			AutoSaveCommandResult studied = await autoSave.HandleAsync(
				session,
				handler,
				new CourseStudyCommand(course.Id, Guid.NewGuid()));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

			Assert.IsTrue(studied.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, studied.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			Assert.IsTrue(loaded.Data.Courses.HasStudyProgress);
			Assert.AreEqual(180, loaded.Data.Courses.StudyProgress[0].RemainingMinutes);

			GameState restoredState = CreateState(catalog, loaded.Data.Character.Money.Cents);
			restoredState.Restore(new GameStateSnapshot(
				loaded.Data.Character,
				loaded.Data.TotalMinutes,
				loaded.Data.RandomState,
				loaded.Data.PcRating,
				loaded.Data.Career,
				loaded.Data.Equipment,
				loaded.Data.Software,
				loaded.Data.Courses));

			Assert.IsTrue(restoredState.Courses.TryGetRemainingMinutes(course.Id, out int restoredRemainingMinutes));
			Assert.AreEqual(180, restoredRemainingMinutes);
			Assert.AreEqual(540, restoredState.Clock.TotalMinutes);
			Assert.AreEqual(12, restoredState.Character.Xp);
			Assert.AreEqual(80, restoredState.Character.Energy);
		}

		[Test]
		public async Task Handle_ReplayedStudyAfterReload_DoesNotAwardXpOrTimeAgain()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			Guid operationId = Guid.NewGuid();
			CourseStudyCommand command = new CourseStudyCommand(course.Id, operationId);

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 73, 1));
				GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(new InMemorySavePort());
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);
				AutoSaveCommandResult first = await autoSave.HandleAsync(session, handler, command);
				SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

				Assert.IsTrue(first.CommandResult.Succeeded);
				Assert.AreEqual(SaveStatus.Succeeded, first.SaveStatus);
				Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);

				GameDataSource restoredSource = new GameDataSource();
				ClassicCatalogProvider restoredCatalogProvider = new ClassicCatalogProvider(restoredSource);
				ClassicGameSessionFactory restoredFactory = new ClassicGameSessionFactory(restoredSource, restoredCatalogProvider);
				GameSessionState restoredSessionState = await restoredFactory.RestoreAsync(loaded.Data);
				CourseStudyCommandHandler restoredHandler = new CourseStudyCommandHandler(
					restoredSessionState.State,
					restoredCatalogProvider.Catalog.Courses);
				CommandResult replay = restoredHandler.Handle(command);

				Assert.IsTrue(replay.IsReplay);
				Assert.AreEqual(12, restoredSessionState.State.Character.Xp);
				Assert.AreEqual(540, restoredSessionState.State.Clock.TotalMinutes);
				Assert.IsTrue(restoredSessionState.State.Courses.TryGetRemainingMinutes(course.Id, out int remainingMinutes));
				Assert.AreEqual(180, remainingMinutes);
			}
		}

		[Test]
		public async Task Handle_AutosavesCourseCompletionAndRestoresQualificationAfterReload()
		{
			ClassicCatalog catalog = LoadCatalog();
			CourseDefinition course = catalog.Courses.Get(ContentId.Create("classic.course.csharp"));
			GameState state = CreateState(catalog, course.CostMinor);
			PurchaseCourse(state, course);
			state.Courses.Restore(new CourseSnapshot(
				new[] { course.Id },
				new[] { new CourseProgressSnapshot(course.Id, 30) }));
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 73, 1));
			GameSessionSavePortAdapter savePort = new GameSessionSavePortAdapter(new InMemorySavePort());
			AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
			CourseStudyCommandHandler handler = new CourseStudyCommandHandler(state, catalog.Courses);
			AutoSaveCommandResult studied = await autoSave.HandleAsync(
				session,
				handler,
				new CourseStudyCommand(course.Id, Guid.NewGuid()));
			SaveResult<GameSessionSaveData> loaded = await savePort.LoadAsync();

			Assert.IsTrue(studied.CommandResult.Succeeded);
			Assert.AreEqual(course.RewardXp + 6, studied.CommandResult.XpDelta);
			Assert.AreEqual(SaveStatus.Succeeded, studied.SaveStatus);
			Assert.AreEqual(SaveStatus.Succeeded, loaded.Status);
			CollectionAssert.Contains(loaded.Data.Career.CompletedCourseIds, course.Id);
			Assert.IsTrue(loaded.Data.Courses.HasStudyProgress);
			Assert.AreEqual(0, loaded.Data.Courses.StudyProgress[0].RemainingMinutes);

			GameState restoredState = CreateState(catalog, loaded.Data.Character.Money.Cents);
			restoredState.Restore(new GameStateSnapshot(
				loaded.Data.Character,
				loaded.Data.TotalMinutes,
				loaded.Data.RandomState,
				loaded.Data.PcRating,
				loaded.Data.Career,
				loaded.Data.Equipment,
				loaded.Data.Software,
				loaded.Data.Courses));

			CollectionAssert.Contains(restoredState.Career.CompletedCourseIds, course.Id);
			Assert.IsTrue(restoredState.Courses.TryGetRemainingMinutes(course.Id, out int restoredRemainingMinutes));
			Assert.AreEqual(0, restoredRemainingMinutes);
			Assert.AreEqual(course.RewardXp + 6, restoredState.Character.Xp);
		}
	}
}