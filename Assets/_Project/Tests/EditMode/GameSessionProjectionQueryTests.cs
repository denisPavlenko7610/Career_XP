using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameSessionProjectionQueryTests
	{
		private const string ActionId = "test.action.projection";
		private static readonly Guid OperationId = new Guid("11111111-1111-1111-1111-111111111111");

		private sealed class TestContentDefinition : IContentDefinition
		{
			public TestContentDefinition(ContentId id)
			{
				Id = id;
			}

			public ContentId Id { get; }
		}

		private sealed class FakeSavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				SaveCalls++;

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(data));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private static ContentCatalog<ActionDefinition> CreateActionCatalog(int minimumEnergy = 15)
		{
			ContentId actionId = ContentId.Create(ActionId);
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.projection.name",
				60,
				0,
				new ActionRequirement(actionId, minimumEnergy, 0, null),
				new ActionEffect(actionId, 25, -10, 0, 500),
				0,
				"test.handler");

			return new ContentCatalog<ActionDefinition>(new ActionDefinition[] { action });
		}

		[Test]
		public void ContentCatalog_NullItems_ThrowsArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => new ContentCatalog<IContentDefinition>(null));
		}

		[Test]
		public void ContentCatalog_NullItem_ThrowsArgumentException()
		{
			IContentDefinition[] items = { null };

			ArgumentException exception = Assert.Throws<ArgumentException>(() => new ContentCatalog<IContentDefinition>(items));

			StringAssert.Contains("Catalog contains a null definition", exception.Message);
		}

		[Test]
		public void ContentCatalog_InvalidItemId_ThrowsArgumentException()
		{
			IContentDefinition[] items = { new TestContentDefinition(default(ContentId)) };

			ArgumentException exception = Assert.Throws<ArgumentException>(() => new ContentCatalog<IContentDefinition>(items));

			StringAssert.Contains("Catalog contains a definition with an invalid id", exception.Message);
		}

		[Test]
		public void ContentCatalog_DuplicateId_ThrowsArgumentException()
		{
			ContentId id = ContentId.Create("test.catalog.duplicate");
			IContentDefinition[] items = { new TestContentDefinition(id), new TestContentDefinition(id) };

			ArgumentException exception = Assert.Throws<ArgumentException>(() => new ContentCatalog<IContentDefinition>(items));

			StringAssert.Contains("Duplicate id " + id.Value, exception.Message);
		}

		[Test]
		public void ContentCatalog_ValidItems_CreatesCatalog()
		{
			ContentId id = ContentId.Create("test.catalog.valid");
			IContentDefinition item = new TestContentDefinition(id);
			ContentCatalog<IContentDefinition> catalog = new ContentCatalog<IContentDefinition>(new[] { item });

			Assert.AreEqual(1, catalog.Count);
			Assert.AreSame(item, catalog.Get(id));
		}

		private static GameState CreateState(int energy = 85)
		{
			return GameState.StartNew(
				new StartingConfig(15000, 0, 0, 80, energy, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		private static GameSessionProjection CreateProjection(
			GameSnapshot snapshot,
			IReadOnlyList<ActionQueryResult> actions,
			BankProjection bank)
		{
			ConstructorInfo constructor = typeof(GameSessionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(GameSnapshot),
					typeof(IReadOnlyList<ActionQueryResult>),
					typeof(BankProjection),
					typeof(CareerWorkProjection),
					typeof(PcEquipmentProjection),
					typeof(SoftwareProjection),
					typeof(LearningProjection),
					typeof(FoodRestProjection),
					typeof(TournamentProjection),
					typeof(PropertyProjection),
					typeof(BusinessProjection),
					typeof(WorldProjection),
					typeof(GoodsProjection)
				},
				null);
			Assert.IsNotNull(constructor, "GameSessionProjection constructor was not found");

			return (GameSessionProjection)constructor.Invoke(new object[]
			{
				snapshot,
				actions,
				bank,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null,
				null
			});
		}

		private static TException AssertProjectionConstructorThrows<TException>(
			GameSnapshot snapshot,
			IReadOnlyList<ActionQueryResult> actions,
			BankProjection bank)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(snapshot, actions, bank));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static HousingOptionProjection CreateHousingOptionProjection(
			HousingDefinition definition,
			bool isOwned,
			bool isActive,
			bool canActivate,
			bool canPurchase,
			bool canSell,
			int effectBps,
			long monthlyCostMinor,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor)
		{
			ConstructorInfo constructor = typeof(HousingOptionProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(HousingDefinition),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(bool),
					typeof(int),
					typeof(long),
					typeof(long),
					typeof(long),
					typeof(string)
				},
				null);
			Assert.IsNotNull(constructor, "HousingOptionProjection constructor was not found");

			return (HousingOptionProjection)constructor.Invoke(new object[]
			{
				definition,
				isOwned,
				isActive,
				canActivate,
				canPurchase,
				canSell,
				effectBps,
				monthlyCostMinor,
				projectedMonthlyExpensesMinor,
				projectedMonthlyExpensesAfterSaleMinor,
				null
			});
		}

		private static TException AssertHousingOptionProjectionConstructorThrows<TException>(
			HousingDefinition definition,
			bool isOwned,
			bool isActive,
			bool canActivate,
			bool canPurchase,
			bool canSell,
			int effectBps,
			long monthlyCostMinor,
			long projectedMonthlyExpensesMinor,
			long projectedMonthlyExpensesAfterSaleMinor)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateHousingOptionProjection(
					definition,
					isOwned,
					isActive,
					canActivate,
					canPurchase,
					canSell,
					effectBps,
					monthlyCostMinor,
					projectedMonthlyExpensesMinor,
					projectedMonthlyExpensesAfterSaleMinor));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static PropertyProjection CreatePropertyProjection(
			long currentMonthlyExpensesMinor,
			int currentHousingEffectBps,
			int currentTransportEffectBps,
			IEnumerable<HousingOptionProjection> housing,
			IEnumerable<TransportOptionProjection> transport)
		{
			ConstructorInfo constructor = typeof(PropertyProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(long),
					typeof(int),
					typeof(int),
					typeof(IEnumerable<HousingOptionProjection>),
					typeof(IEnumerable<TransportOptionProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "PropertyProjection constructor was not found");

			return (PropertyProjection)constructor.Invoke(new object[]
			{
				currentMonthlyExpensesMinor,
				currentHousingEffectBps,
				currentTransportEffectBps,
				housing,
				transport
			});
		}

		private static TException AssertPropertyProjectionConstructorThrows<TException>(
			long currentMonthlyExpensesMinor,
			IEnumerable<HousingOptionProjection> housing,
			IEnumerable<TransportOptionProjection> transport)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreatePropertyProjection(
					currentMonthlyExpensesMinor,
					0,
					0,
					housing,
					transport));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		private static GameSessionProjection CreateSessionProjection()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(15), 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, CreateActionCatalog());
				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);

				return projection;
			}
		}

		[Test]
		public void GameSessionState_NullState_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionState(null, 17, 1));

			Assert.AreEqual("state", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void GameSessionState_NonPositiveContentVersion_ThrowsArgumentOutOfRangeException(int contentVersion)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new GameSessionState(CreateState(), 17, contentVersion));

			Assert.AreEqual("contentVersion", exception.ParamName);
		}

		[TestCase(1, long.MinValue)]
		[TestCase(int.MaxValue, long.MaxValue)]
		public void GameSessionState_ValidValues_PreservesStateAndMetadata(int contentVersion, long gameSeed)
		{
			GameState state = CreateState();
			GameSessionState sessionState = new GameSessionState(state, gameSeed, contentVersion);

			Assert.AreSame(state, sessionState.State);
			Assert.AreEqual(gameSeed, sessionState.GameSeed);
			Assert.AreEqual(contentVersion, sessionState.ContentVersion);
		}

		[Test]
		public void Constructor_NullSessionForActionProvider_ThrowsArgumentNullException()
		{
			Func<ContentCatalog<ActionDefinition>> getActions = () => CreateActionCatalog();
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionProjectionQueryService(null, getActions));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void Constructor_NullActionProvider_ThrowsArgumentNullException()
		{
			using (GameSession session = new GameSession())
			{
				Func<ContentCatalog<ActionDefinition>> getActions = null;
				ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
					() => new GameSessionProjectionQueryService(session, getActions));

				Assert.AreEqual("getActions", exception.ParamName);
			}
		}

		[Test]
		public void Constructor_NullSessionForClassicCatalogProvider_ThrowsArgumentNullException()
		{
			Func<ClassicCatalog> getClassicCatalog = () => null;
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionProjectionQueryService(null, getClassicCatalog));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void Constructor_NullClassicCatalogProvider_ThrowsArgumentNullException()
		{
			using (GameSession session = new GameSession())
			{
				Func<ClassicCatalog> getClassicCatalog = null;
				ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
					() => new GameSessionProjectionQueryService(session, getClassicCatalog));

				Assert.AreEqual("getClassicCatalog", exception.ParamName);
			}
		}

		[Test]
		public void TryGetProjection_WithoutSessionState_ReturnsFalse()
		{
			using (GameSession session = new GameSession())
			{
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, CreateActionCatalog());

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsFalse(hasProjection);
				Assert.IsNull(projection);
			}
		}

		[Test]
		public void TryGetProjection_WithSessionState_ReturnsImmutableVersionedUiData()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(15), 17, 1));
				GameState state = session.State;
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, CreateActionCatalog());

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.AreEqual(session.SessionId, projection.SessionId);
				Assert.AreEqual(0, projection.Revision);
				Assert.AreEqual(15000, projection.Snapshot.MoneyMinor);
				Assert.AreEqual(0, projection.Snapshot.Xp);
				Assert.AreEqual(480, projection.Snapshot.TotalMinutes);
				Assert.AreEqual(1, projection.Actions.Count);
				Assert.IsTrue(projection.Actions[0].IsAvailable, "The action must be available at its exact energy requirement");
				Assert.AreEqual(25, projection.Actions[0].RewardXp);
				Assert.AreEqual(15000, state.Character.MoneyMinor);
				Assert.AreEqual(0, state.Character.Xp);
				Assert.AreEqual(480, state.Clock.TotalMinutes);
				Assert.Throws<NotSupportedException>(() => ((IList<ActionQueryResult>)projection.Actions).Add(default(ActionQueryResult)));
			}
		}

		[Test]
		public void GameSessionProjection_ValidArguments_CopiesActionsAndProjectsValues()
		{
			GameSessionProjection source = CreateSessionProjection();
			List<ActionQueryResult> actions = new List<ActionQueryResult>(source.Actions);
			GameSessionProjection projection = CreateProjection(source.Snapshot, actions, source.Bank);

			Assert.AreEqual(source.SessionId, projection.SessionId);
			Assert.AreEqual(source.Revision, projection.Revision);
			Assert.AreSame(source.Bank, projection.Bank);
			Assert.AreEqual(source.Actions.Count, projection.Actions.Count);
			Assert.AreEqual(source.Actions[0].ActionId, projection.Actions[0].ActionId);
			Assert.Throws<NotSupportedException>(() => ((IList<ActionQueryResult>)projection.Actions).Add(default(ActionQueryResult)));

			actions.Clear();

			Assert.AreEqual(1, projection.Actions.Count);
		}

		[Test]
		public void GameSessionProjection_EmptyActions_AcceptsBoundary()
		{
			GameSessionProjection source = CreateSessionProjection();
			GameSessionProjection projection = CreateProjection(source.Snapshot, new ActionQueryResult[0], source.Bank);

			Assert.AreEqual(0, projection.Actions.Count);
		}

		[Test]
		public void GameSessionProjection_EmptySessionId_ThrowsArgumentException()
		{
			GameSessionProjection source = CreateSessionProjection();
			ArgumentException exception = AssertProjectionConstructorThrows<ArgumentException>(
				default(GameSnapshot),
				source.Actions,
				source.Bank);

			Assert.AreEqual("snapshot", exception.ParamName);
			StringAssert.Contains("A session projection requires an active session id", exception.Message);
		}

		[Test]
		public void GameSessionProjection_NullActions_ThrowsArgumentNullException()
		{
			GameSessionProjection source = CreateSessionProjection();
			ArgumentNullException exception = AssertProjectionConstructorThrows<ArgumentNullException>(
				source.Snapshot,
				null,
				source.Bank);

			Assert.AreEqual("actions", exception.ParamName);
		}

		[Test]
		public void GameSessionProjection_NullBank_ThrowsArgumentNullException()
		{
			GameSessionProjection source = CreateSessionProjection();
			ArgumentNullException exception = AssertProjectionConstructorThrows<ArgumentNullException>(
				source.Snapshot,
				source.Actions,
				null);

			Assert.AreEqual("bank", exception.ParamName);
		}

		[Test]
		public void TryGetProjection_WithBankState_ReportsBalancesForecastAndNextInterestMonth()
		{
			GameState state = CreateState();
			Assert.IsTrue(state.Bank.TryDeposit(Money.FromCents(10000)));
			state.Bank.BeginMonth();
			Assert.IsTrue(state.Bank.TryWithdraw(Money.FromCents(2000)));

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, CreateActionCatalog());

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.AreEqual(7000, projection.Bank.WalletBalance.Cents);
				Assert.AreEqual(8000, projection.Bank.DepositBalance.Cents);
				Assert.AreEqual(8000, projection.Bank.MinimumBalanceThisMonth.Cents);
				Assert.AreEqual(40, projection.Bank.ProjectedInterest.Cents);
				Assert.AreEqual(2, projection.Bank.NextInterestMonth);
			}
		}

		[Test]
		public void TryGetProjection_WhenMonthlyInterestExceedsCap_ReportsMaximumForecast()
		{
			GameState state = GameState.StartNew(
				new StartingConfig(30000000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
			Assert.IsTrue(state.Bank.TryDeposit(Money.FromCents(30000000)));
			state.Bank.BeginMonth();

			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(state, 17, 1));
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, CreateActionCatalog());

				bool hasProjection = query.TryGetProjection(out GameSessionProjection projection);

				Assert.IsTrue(hasProjection);
				Assert.AreEqual(100000, projection.Bank.ProjectedInterest.Cents);
			}
		}

		[Test]
		public void TryGetProjection_WhenCatalogBecomesAvailable_SucceedsOnRetry()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(), 17, 1));
				ContentCatalog<ActionDefinition> catalog = CreateActionCatalog();
				bool catalogAvailable = false;
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(
					session,
					() => catalogAvailable ? catalog : null);

				Assert.IsFalse(query.TryGetProjection(out GameSessionProjection unavailable));
				Assert.IsNull(unavailable);

				catalogAvailable = true;

				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection available));
				Assert.AreEqual(1, available.Actions.Count);
			}
		}

		[Test]
		public void SuccessfulCommand_IncrementsRevisionAndRefreshesProjection()
		{
			using (GameSession session = new GameSession())
			{
				GameState state = CreateState();
				session.ReplaceState(new GameSessionState(state, 17, 1));
				ContentCatalog<ActionDefinition> catalog = CreateActionCatalog();
				ActionDefinition action = catalog.All[0];
				ActionCommandHandler handler = new ActionCommandHandler(state, catalog);
				FakeSavePort savePort = new FakeSavePort();
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalog);
				Guid sessionId = session.SessionId;

				AutoSaveCommandResult commandResult = autoSave.HandleAsync(
					session,
					handler,
					new PerformActionCommand(action.Id, action.DurationMinutes, OperationId)).GetAwaiter().GetResult();

				Assert.IsTrue(commandResult.CommandResult.Succeeded);
				Assert.AreEqual(1, savePort.SaveCalls);
				Assert.AreEqual(sessionId, session.SessionId);
				Assert.AreEqual(1, session.Revision);
				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
				Assert.AreEqual(sessionId, projection.SessionId);
				Assert.AreEqual(1, projection.Revision);
				Assert.AreEqual(15500, projection.Snapshot.MoneyMinor);
				Assert.AreEqual(25, projection.Snapshot.Xp);
				Assert.AreEqual(540, projection.Snapshot.TotalMinutes);
			}
		}

		[Test]
		public void RefusedCommand_DoesNotIncrementRevisionOrChangeProjection()
		{
			using (GameSession session = new GameSession())
			{
				GameState state = CreateState();
				session.ReplaceState(new GameSessionState(state, 17, 1));
				ContentCatalog<ActionDefinition> catalog = CreateActionCatalog();
				ActionDefinition action = catalog.All[0];
				ActionCommandHandler handler = new ActionCommandHandler(state, catalog);
				FakeSavePort savePort = new FakeSavePort();
				AutoSaveCommandService autoSave = new AutoSaveCommandService(savePort);
				GameSessionProjectionQueryService query = new GameSessionProjectionQueryService(session, catalog);

				AutoSaveCommandResult commandResult = autoSave.HandleAsync(
					session,
					handler,
					new PerformActionCommand(action.Id, action.DurationMinutes - 1, OperationId)).GetAwaiter().GetResult();

				Assert.AreEqual(CommandStatus.InvalidDuration, commandResult.CommandResult.Status);
				Assert.AreEqual(0, savePort.SaveCalls);
				Assert.AreEqual(0, session.Revision);
				Assert.IsTrue(query.TryGetProjection(out GameSessionProjection projection));
				Assert.AreEqual(0, projection.Revision);
				Assert.AreEqual(15000, projection.Snapshot.MoneyMinor);
				Assert.AreEqual(0, projection.Snapshot.Xp);
				Assert.AreEqual(480, projection.Snapshot.TotalMinutes);
			}
		}

		[Test]
		public void ReplaceState_CreatesNewSessionIdentityAndResetsRevision()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(), 17, 1));
				Guid firstSessionId = session.SessionId;
				session.ReplaceState(new GameSessionState(CreateState(), 18, 1));

				Assert.AreNotEqual(Guid.Empty, session.SessionId);
				Assert.AreNotEqual(firstSessionId, session.SessionId);
				Assert.AreEqual(0, session.Revision);
			}
		}

		[Test]
		public void HousingOptionProjection_ValidDefinition_ProjectsProperties()
		{
			HousingDefinition definition = new HousingDefinition(
				ContentId.Create("classic.housing.projection.test"),
				"test.housing.projection",
				HousingOwnershipType.Rental,
				0,
				12000,
				30);
			HousingOptionProjection projection = CreateHousingOptionProjection(
				definition,
				true,
				true,
				false,
				true,
				false,
				250,
				12000,
				15000,
				3000);

			Assert.AreSame(definition, projection.Definition);
			Assert.IsTrue(projection.IsOwned);
			Assert.IsTrue(projection.IsActive);
			Assert.IsFalse(projection.CanActivate);
			Assert.IsTrue(projection.CanPurchase);
			Assert.IsFalse(projection.CanSell);
			Assert.AreEqual(250, projection.EffectBps);
			Assert.AreEqual(12000, projection.MonthlyCostMinor);
			Assert.AreEqual(15000, projection.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(3000, projection.ProjectedMonthlyExpensesAfterSaleMinor);
		}

		[Test]
		public void HousingOptionProjection_NullDefinition_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertHousingOptionProjectionConstructorThrows<ArgumentNullException>(
				null,
				false,
				false,
				false,
				false,
				false,
				0,
				0,
				0,
				0);

			Assert.AreEqual("definition", exception.ParamName);
		}

		[Test]
		public void HousingOptionProjection_ZeroValues_AreAccepted()
		{
			HousingDefinition definition = new HousingDefinition(
				ContentId.Create("classic.housing.projection.empty"),
				"test.housing.projection.empty",
				HousingOwnershipType.Free,
				0,
				0,
				0);
			HousingOptionProjection projection = CreateHousingOptionProjection(
				definition,
				false,
				false,
				false,
				false,
				false,
				0,
				0,
				0,
				0);

			Assert.AreSame(definition, projection.Definition);
			Assert.AreEqual(0, projection.EffectBps);
			Assert.AreEqual(0, projection.MonthlyCostMinor);
			Assert.AreEqual(0, projection.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(0, projection.ProjectedMonthlyExpensesAfterSaleMinor);
		}

		[Test]
		public void PropertyProjection_NegativeMonthlyExpenses_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertPropertyProjectionConstructorThrows<ArgumentOutOfRangeException>(
				-1,
				new HousingOptionProjection[0],
				new TransportOptionProjection[0]);

			Assert.AreEqual("currentMonthlyExpensesMinor", exception.ParamName);
		}

		[Test]
		public void PropertyProjection_NullHousing_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertPropertyProjectionConstructorThrows<ArgumentNullException>(
				0,
				null,
				new TransportOptionProjection[0]);

			Assert.AreEqual("housing", exception.ParamName);
		}

		[Test]
		public void PropertyProjection_NullTransport_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertPropertyProjectionConstructorThrows<ArgumentNullException>(
				0,
				new HousingOptionProjection[0],
				null);

			Assert.AreEqual("transport", exception.ParamName);
		}

		[Test]
		public void PropertyProjection_ZeroMonthlyExpenses_IsAccepted()
		{
			PropertyProjection projection = CreatePropertyProjection(
				0,
				0,
				0,
				new HousingOptionProjection[0],
				new TransportOptionProjection[0]);

			Assert.AreEqual(0, projection.CurrentMonthlyExpensesMinor);
			Assert.AreEqual(0, projection.Housing.Count);
			Assert.AreEqual(0, projection.Transport.Count);
		}

		[Test]
		public void PropertyProjection_ExactBalancesAllowOffersAndShowCandidateCosts()
		{
			ContentCatalog<HousingDefinition> housing = CreatePropertyHousingCatalog();
			ContentCatalog<TransportDefinition> transports = CreatePropertyTransportCatalog();
			GameState state = CreatePropertyState(35000);

			PropertyProjection projection = new PropertyProjectionQueryService(state, housing, transports).GetProjection();
			HousingOptionProjection rental = FindHousing(projection, "classic.housing.02");
			HousingOptionProjection purchase = FindHousing(projection, "classic.housing.06");
			TransportOptionProjection transport = projection.Transport[0];

			Assert.AreEqual(0, projection.CurrentMonthlyExpensesMinor);
			Assert.IsTrue(rental.CanActivate, "An exact rent balance must allow moving in");
			Assert.IsTrue(purchase.CanPurchase, "An exact purchase balance must allow buying");
			Assert.IsTrue(transport.CanPurchase);
			Assert.AreEqual(10000, rental.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(175, purchase.ProjectedMonthlyExpensesMinor);
			Assert.AreEqual(80, transport.ProjectedMonthlyExpensesMinor);
		}

		[Test]
		public void PropertyProjection_InsufficientRentRefusesWithoutChangingState()
		{
			ContentCatalog<HousingDefinition> housing = CreatePropertyHousingCatalog();
			ContentCatalog<TransportDefinition> transports = CreatePropertyTransportCatalog();
			GameState state = CreatePropertyState(9999);
			ContentId rentalId = ContentId.Create("classic.housing.02");
			CommandResult result = new HousingChangeCommandHandler(state, housing).Handle(
				new ChangeHousingCommand(rentalId, Guid.NewGuid()));
			PropertyProjection projection = new PropertyProjectionQueryService(state, housing, transports).GetProjection();

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.Status);
			Assert.AreEqual(HousingSnapshot.BasicHousingIdValue, state.Housing.ActiveHousingId.Value);
			Assert.AreEqual(9999, state.Character.Wallet.Balance.Cents);
			Assert.IsFalse(FindHousing(projection, "classic.housing.02").CanActivate);
			Assert.IsFalse(FindHousing(projection, "classic.housing.06").CanPurchase);
		}

		[Test]
		public void PropertyProjection_AfterHousingAndTransportChanges_RefreshesEffectsAndExpenses()
		{
			ContentCatalog<HousingDefinition> housing = CreatePropertyHousingCatalog();
			ContentCatalog<TransportDefinition> transports = CreatePropertyTransportCatalog();
			GameState state = CreatePropertyState(100000);
			ContentId rentalId = ContentId.Create("classic.housing.02");
			ContentId transportId = ContentId.Create("classic.transport.01");
			CommandResult housingResult = new HousingChangeCommandHandler(state, housing).Handle(
				new ChangeHousingCommand(rentalId, Guid.NewGuid()));
			CommandResult transportResult = new TransportTradeCommandHandler(state, transports).Handle(
				new TransportTradeCommand(transportId, TransportTradeAction.Purchase, true, Guid.NewGuid()));
			PropertyProjection projection = new PropertyProjectionQueryService(state, housing, transports).GetProjection();

			Assert.IsTrue(housingResult.Succeeded);
			Assert.IsTrue(transportResult.Succeeded);
			Assert.AreEqual(10080, projection.CurrentMonthlyExpensesMinor);
			Assert.AreEqual(400, projection.CurrentHousingEffectBps);
			Assert.AreEqual(400, projection.CurrentTransportEffectBps);
			Assert.IsTrue(FindHousing(projection, "classic.housing.02").IsActive);
			Assert.IsTrue(projection.Transport[0].IsActive);
		}

		[Test]
		public void PropertyProjection_OwnedHousingSalePreviewRemovesItsMaintenance()
		{
			ContentCatalog<HousingDefinition> housing = CreatePropertyHousingCatalog();
			ContentCatalog<TransportDefinition> transports = CreatePropertyTransportCatalog();
			GameState state = CreatePropertyState(100000);
			ContentId purchaseId = ContentId.Create("classic.housing.06");
			CommandResult purchaseResult = new HousingPurchaseCommandHandler(state, housing).Handle(
				new PurchaseHousingCommand(purchaseId, true, Guid.NewGuid()));
			PropertyProjection projection = new PropertyProjectionQueryService(state, housing, transports).GetProjection();
			HousingOptionProjection purchased = FindHousing(projection, "classic.housing.06");

			Assert.IsTrue(purchaseResult.Succeeded);
			Assert.IsTrue(purchased.IsOwned);
			Assert.IsTrue(purchased.IsActive);
			Assert.AreEqual(175, projection.CurrentMonthlyExpensesMinor);
			Assert.AreEqual(0, purchased.ProjectedMonthlyExpensesAfterSaleMinor);
		}

		private static ContentCatalog<HousingDefinition> CreatePropertyHousingCatalog()
		{
			return new ContentCatalog<HousingDefinition>(new HousingDefinition[]
			{
				new HousingDefinition(ContentId.Create("classic.housing.01"), "test.housing.free", HousingOwnershipType.Free, 0, 0, 10),
				new HousingDefinition(ContentId.Create("classic.housing.02"), "test.housing.rental", HousingOwnershipType.Rental, 0, 10000, 20),
				new HousingDefinition(ContentId.Create("classic.housing.06"), "test.housing.purchase", HousingOwnershipType.Purchase, 35000, 0, 60, 4000, 175)
			});
		}

		private static ContentCatalog<TransportDefinition> CreatePropertyTransportCatalog()
		{
			return new ContentCatalog<TransportDefinition>(new TransportDefinition[]
			{
				new TransportDefinition(ContentId.Create("classic.transport.01"), "test.transport.name", 8000, 400, 4000, 80)
			});
		}

		private static GameState CreatePropertyState(long moneyMinor)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		private static HousingOptionProjection FindHousing(PropertyProjection projection, string id)
		{
			ContentId housingId = ContentId.Create(id);

			foreach (HousingOptionProjection option in projection.Housing)
			{
				if (option.Definition.Id == housingId)
				{
					return option;
				}
			}

			Assert.Fail("The housing option must exist: " + id);

			return null;
		}
	}
}