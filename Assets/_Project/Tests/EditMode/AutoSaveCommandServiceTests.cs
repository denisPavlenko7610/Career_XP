using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class AutoSaveCommandServiceTests
	{
		private sealed class FakeSavePort : IGameSessionSavePort
		{
			public readonly Queue<SaveResult<GameSessionSaveData>> SaveResults = new Queue<SaveResult<GameSessionSaveData>>();
			public TaskCompletionSource<SaveResult<GameSessionSaveData>> PendingSave;
			public readonly List<GameSessionSaveData> SavedData = new List<GameSessionSaveData>();

			public int SaveCalls { get; private set; }

			public GameSessionSaveData LastData { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, System.Threading.CancellationToken cancellationToken = default)
			{
				SaveCalls++;
				LastData = data;
				SavedData.Add(data);

				if (PendingSave != null)
				{
					return PendingSave.Task;
				}

				SaveResult<GameSessionSaveData> result = SaveResults.Count == 0
					? SaveResult<GameSessionSaveData>.Success(null)
					: SaveResults.Dequeue();

				return Task.FromResult(result);
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(System.Threading.CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		private static ClassicCatalog _catalog;

		private static ClassicCatalog Catalog
		{
			get
			{
				if (_catalog == null)
				{
					_catalog = new ClassicCatalogLoader(Read).Load();
				}

				return _catalog;
			}
		}

		private static string Read(string path)
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static GameState NewGame(long money = 15000)
		{
			PcEquipmentState equipment = new PcEquipmentState(Catalog.Equipment.All);

			foreach (PcEquipmentDefinition item in Catalog.Equipment.All)
			{
				if (item.Tier == 1)
				{
					equipment.TryAddOwnedItem(item);
					equipment.Equip(item.Slot, item.Id);
				}
			}

			return GameState.StartNew(
				new StartingConfig(money, 0, 0, 80, 85, 480),
				NeedsConfigLoader.Load(Read),
				GameCalendarLoader.Load(Read),
				1,
				equipment);
		}

		private static GameSession CreateSession(GameState state)
		{
			GameSession session = new GameSession();
			session.ReplaceState(new GameSessionState(state, 1, 1));

			return session;
		}

		private static PerformActionCommand CreateCommand(string actionId, Guid operationId)
		{
			ActionDefinition action = Catalog.Actions.Get(ContentId.Create(actionId));

			return new PerformActionCommand(action.Id, action.DurationMinutes, operationId);
		}

		[Test]
		public async Task SuccessfulCommand_SavesCommittedState()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.IsFalse(result.HasSaveWarning);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(16200, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(10, savePort.LastData.Character.Xp);
			Assert.AreEqual(540, savePort.LastData.TotalMinutes);
		}

		[Test]
		public async Task SuccessfulBankTransfer_SavesBothAccountBalances()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "250", Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(14750, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(250, savePort.LastData.Bank.DepositBalance.Cents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task RefusedBankTransfer_DoesNotSaveOrMutateAccounts()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			BankTransferCommandHandler handler = new BankTransferCommandHandler(state);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			BankTransferCommand command = new BankTransferCommand(BankTransferDirection.Deposit, "15001", Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.AreEqual(CommandStatus.InsufficientFunds, result.CommandResult.Status);
			Assert.IsFalse(result.SaveStatus.HasValue);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(15000, state.Character.Wallet.Balance.Cents);
			Assert.AreEqual(0, state.Bank.DepositBalance.Cents);
		}

		[Test]
		public async Task SuccessfulEquipmentPurchase_SavesBalanceAndLoadout()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			PcEquipmentDefinition cpuUpgrade = Catalog.Equipment.Get(ContentId.Create("classic.pc.cpu.2"));
			PcEquipmentTradeCommandHandler handler = new PcEquipmentTradeCommandHandler(state, Catalog.Equipment);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			PcEquipmentTradeCommand command = new PcEquipmentTradeCommand(
				PcEquipmentTradeKind.Purchase,
				cpuUpgrade.Id,
				Guid.NewGuid());

			AutoSaveCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(8750, savePort.LastData.Character.Money.Cents);
			CollectionAssert.Contains(savePort.LastData.Equipment.OwnedItemIds, cpuUpgrade.Id);
			CollectionAssert.Contains(savePort.LastData.Equipment.EquippedItemIds, cpuUpgrade.Id);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulBusinessPurchase_SavesOwnershipAndPurchaseExpense()
		{
			BusinessDefinition business = Catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			GameState state = NewGame(business.SetupCostMinor);
			state.Career.Restore(new CareerProgressionSnapshot(business.RequiredRankId, new ContentId[0], 0));
			GameSession session = CreateSession(state);
			BusinessPurchaseCommandHandler handler = new BusinessPurchaseCommandHandler(state, Catalog.Businesses, Catalog.Ranks);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new PurchaseBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(0, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(1, savePort.LastData.Businesses.OwnedBusinesses.Count);
			Assert.AreEqual(business.Id, savePort.LastData.Businesses.OwnedBusinesses[0].BusinessId);
			Assert.AreEqual(BusinessSnapshot.PlayerOwnerId, savePort.LastData.Businesses.OwnedBusinesses[0].OwnerId);
			Assert.AreEqual(1, savePort.LastData.FinancialJournal.Entries.Count);
			Assert.AreEqual("finance.journal.source.business_purchase", savePort.LastData.FinancialJournal.Entries[0].SourceKey);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulBusinessUpgrade_SavesNewLevelAndUpgradeExpense()
		{
			BusinessDefinition business = Catalog.Businesses.Get(ContentId.Create("classic.business.01"));
			long upgradeCostMinor = business.GetUpgradeCostMinor(2);
			GameState state = NewGame(upgradeCostMinor);
			state.Businesses.TryPurchase(business.Id, BusinessSnapshot.PlayerOwnerId, 0);
			GameSession session = CreateSession(state);
			BusinessUpgradeCommandHandler handler = new BusinessUpgradeCommandHandler(state, Catalog.Businesses);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new UpgradeBusinessCommand(business.Id, Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(0, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(2, savePort.LastData.Businesses.OwnedBusinesses[0].Level);
			Assert.AreEqual(1, savePort.LastData.FinancialJournal.Entries.Count);
			Assert.AreEqual("finance.journal.source.business_upgrade", savePort.LastData.FinancialJournal.Entries[0].SourceKey);
			Assert.AreEqual(upgradeCostMinor, savePort.LastData.FinancialJournal.Entries[0].AmountCents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulCorporationOpening_SavesCreatedMilestone()
		{
			GameState state = NewGame(Catalog.CorporationRequirements.MinimumCapitalMinor);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.01"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.02"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			state.Businesses.TryPurchase(ContentId.Create("classic.business.03"), BusinessSnapshot.PlayerOwnerId, state.Clock.TotalMinutes);
			GameSession session = CreateSession(state);
			OpenCorporationCommandHandler handler = new OpenCorporationCommandHandler(state, Catalog.CorporationRequirements);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new OpenCorporationCommand(Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.IsTrue(savePort.LastData.Corporation.IsCreated);
			Assert.AreEqual(state.Clock.TotalMinutes, savePort.LastData.Corporation.CreatedAtMinute);
			Assert.AreEqual(Catalog.CorporationRequirements.MinimumCapitalMinor, savePort.LastData.Character.Money.Cents);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task SuccessfulPromotion_SavesCommittedCareerRank()
		{
			GameState state = NewGame();
			state.Character.AddXp(80);
			state.Career.RecordCourseCompletion(ContentId.Create("classic.course.basics"));
			GameSession session = CreateSession(state);
			PromotionCommandHandler handler = new PromotionCommandHandler(state, Catalog.Ranks);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				new PromoteCareerCommand(ContentId.Create("classic.rank.02"), Guid.NewGuid()));

			Assert.IsTrue(result.CommandResult.Succeeded, result.CommandResult.ToString());
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual("classic.rank.02", savePort.LastData.Career.CurrentRankId.Value);
			Assert.AreEqual(1, savePort.SaveCalls);
		}

		[Test]
		public async Task RefusedCommand_DoesNotSaveOrMutateState()
		{
			GameState state = NewGame(299);
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.rest.3", Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.RequirementNotMet, result.CommandResult.Status);
			Assert.IsFalse(result.SaveStatus.HasValue);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(299, state.Character.MoneyMinor);
		}

		[Test]
		public async Task FailedSave_RetrySameOperationId_DoesNotApplyRewardTwice()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			List<SaveStatus?> statuses = new List<SaveStatus?>();
			service.SaveStatusChanged += statuses.Add;
			Guid operationId = Guid.NewGuid();
			PerformActionCommand command = CreateCommand("classic.action.simple_order", operationId);

			AutoSaveCommandResult first = await service.HandleAsync(session, handler, command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			long minuteAfterFirst = state.Clock.TotalMinutes;
			AutoSaveCommandResult retry = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(first.CommandResult.Succeeded);
			Assert.IsTrue(first.HasSaveWarning);
			Assert.AreEqual(SaveStatus.Failed, first.SaveStatus);
			Assert.IsTrue(retry.CommandResult.IsReplay);
			Assert.IsTrue(retry.CommandResult.Succeeded);
			Assert.IsFalse(retry.HasSaveWarning);
			Assert.AreEqual(1, session.Revision);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(minuteAfterFirst, state.Clock.TotalMinutes);
			CollectionAssert.AreEqual(new SaveStatus?[] { SaveStatus.Failed, SaveStatus.Succeeded }, statuses);
		}

		[Test]
		public async Task CommandWhileSavePending_IsCommittedAndSavedAfterLatestSnapshot()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort
			{
				PendingSave = new TaskCompletionSource<SaveResult<GameSessionSaveData>>()
			};
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			Task<AutoSaveCommandResult> firstTask = service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsTrue(service.IsBusy);

			Task<AutoSaveCommandResult> secondTask = service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.NewGuid()));

			Assert.IsFalse(secondTask.IsCompleted);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(20, state.Character.Xp);
			Assert.AreEqual(17400, state.Character.MoneyMinor);
			Assert.AreEqual(2, session.Revision);

			savePort.PendingSave.SetResult(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandResult first = await firstTask;
			AutoSaveCommandResult second = await secondTask;

			Assert.IsTrue(first.CommandResult.Succeeded);
			Assert.IsTrue(second.CommandResult.Succeeded);
			Assert.IsFalse(service.IsBusy);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(2, savePort.SavedData.Count);
			Assert.AreEqual(16200, savePort.SavedData[0].Character.Money.Cents);
			Assert.AreEqual(10, savePort.SavedData[0].Character.Xp);
			Assert.AreEqual(17400, savePort.SavedData[1].Character.Money.Cents);
			Assert.AreEqual(20, savePort.SavedData[1].Character.Xp);
		}

		[Test]
		public async Task InvalidOperationId_DoesNotSave()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);

			AutoSaveCommandResult result = await service.HandleAsync(
				session,
				handler,
				CreateCommand("classic.action.simple_order", Guid.Empty));

			Assert.AreEqual(CommandStatus.InvalidOperation, result.CommandResult.Status);
			Assert.AreEqual(0, savePort.SaveCalls);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public async Task TournamentWin_SavesCareerAndFinancialRewards()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in Catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					answers.Add(new TournamentAnswer(question.Id, question.CorrectIndex));
				}
			}

			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			FakeSavePort savePort = new FakeSavePort();
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid());

			AutoSaveTournamentCommandResult result = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(result.PlayResult.Succeeded);
			Assert.IsTrue(result.PlayResult.Won);
			Assert.AreEqual(SaveStatus.Succeeded, result.SaveStatus);
			Assert.AreEqual(1, savePort.SaveCalls);
			Assert.AreEqual(1, savePort.LastData.Career.TournamentWins);
			Assert.AreEqual(tournament.RewardMinor, savePort.LastData.Character.Money.Cents - 15000);
			Assert.AreEqual(tournament.RewardXp, savePort.LastData.Character.Xp);
		}

		[Test]
		public async Task TournamentWin_RetryAfterFailedSaveDoesNotAwardTwice()
		{
			GameState state = NewGame();
			GameSession session = CreateSession(state);
			TournamentDefinition tournament = Catalog.Tournaments.Get(ContentId.Create("classic.tournament.1"));
			List<TournamentAnswer> answers = new List<TournamentAnswer>();

			foreach (QuizQuestionDefinition question in Catalog.QuizQuestions.All)
			{
				if (question.Difficulty == tournament.Difficulty && answers.Count < tournament.QuestionCount)
				{
					answers.Add(new TournamentAnswer(question.Id, question.CorrectIndex));
				}
			}

			TournamentPlayCommandHandler handler = new TournamentPlayCommandHandler(state, Catalog.Tournaments, Catalog.QuizQuestions);
			FakeSavePort savePort = new FakeSavePort();
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Failure(SaveStatus.Failed));
			savePort.SaveResults.Enqueue(SaveResult<GameSessionSaveData>.Success(null));
			AutoSaveCommandService service = new AutoSaveCommandService(savePort);
			TournamentPlayCommand command = new TournamentPlayCommand(tournament.Id, answers, Guid.NewGuid());

			AutoSaveTournamentCommandResult first = await service.HandleAsync(session, handler, command);
			long moneyAfterFirst = state.Character.MoneyMinor;
			long xpAfterFirst = state.Character.Xp;
			AutoSaveTournamentCommandResult retry = await service.HandleAsync(session, handler, command);

			Assert.IsTrue(first.HasSaveWarning);
			Assert.IsTrue(retry.PlayResult.IsReplay);
			Assert.AreEqual(SaveStatus.Succeeded, retry.SaveStatus);
			Assert.AreEqual(2, savePort.SaveCalls);
			Assert.AreEqual(moneyAfterFirst, state.Character.MoneyMinor);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(1, state.Career.TournamentWins);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}
	}
}