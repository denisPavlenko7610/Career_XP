using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ActionAtomicityTests
	{
		private sealed class FailingStep : IActionStep
		{
			public void Apply(GameState state, ActionDefinition action)
			{
				state.Character.AddXp(1000);
				state.Character.AddKarma(50);
				state.Random.Next(100);

				throw new InvalidOperationException("injected failure");
			}
		}

		private sealed class CountingStep : IActionStep
		{
			public int Calls { get; private set; }

			public void Apply(GameState state, ActionDefinition action)
			{
				Calls++;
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

		private static GameState NewGame()
		{
			return GameState.StartNew(new StartingConfig(15000, 0, 0, 80, 85, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 7);
		}

		private static ActionDefinition PaidAction()
		{
			return new ActionDefinition(
				ContentId.Create("test.action.paid"),
				"test.name",
				60,
				500,
				new ActionRequirement(ContentId.Create("test.action.paid"), 0, 0, null),
				new ActionEffect(ContentId.Create("test.action.paid"), 10, -5, 5),
				0,
				"always");
		}

		private static ContentCatalog<ActionDefinition> PaidCatalog()
		{
			return new ContentCatalog<ActionDefinition>(new[] { PaidAction() });
		}

		[Test]
		public void FailingEffect_DoesNotChargeMoneyOrAdvanceClock()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { new FailingStep() });
			PerformActionCommand command = new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid());

			Assert.Throws<InvalidOperationException>(() => handler.Handle(command));

			Assert.AreEqual(15000, state.Character.MoneyMinor);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void FailingEffect_RestoresEveryValueIncludingRandomState()
		{
			GameState state = NewGame();
			ulong randomBefore = state.Random.State;
			ActionCommandHandler handler = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { new FailingStep() });

			Assert.Throws<InvalidOperationException>(() => handler.Handle(new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid())));

			Assert.AreEqual(0, state.Character.Xp);
			Assert.AreEqual(0, state.Character.Karma);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(0, state.Character.SatietyRemainder);
			Assert.AreEqual(85, state.Character.Energy);
			Assert.AreEqual(randomBefore, state.Random.State);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void FailingEffect_IsLoggedAsFailedAtTheOriginalMinute()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { new FailingStep() });

			Assert.Throws<InvalidOperationException>(() => handler.Handle(new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid())));

			System.Collections.Generic.IReadOnlyList<CommandLogEntry> entries = state.Log.Snapshot();

			Assert.AreEqual(1, entries.Count);
			Assert.AreEqual(CommandOutcome.Failed, entries[0].Outcome);
			Assert.AreEqual(480, entries[0].Minute);
		}

		[Test]
		public void AfterFailure_NextCommandWorksNormally()
		{
			GameState state = NewGame();
			ActionCommandHandler failing = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { new FailingStep() });
			ActionCommandHandler normal = new ActionCommandHandler(state, PaidCatalog());
			PerformActionCommand command = new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid());

			Assert.Throws<InvalidOperationException>(() => failing.Handle(command));

			CommandResult result = normal.Handle(command);

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(14500, state.Character.MoneyMinor);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(10, state.Character.Xp);
			FinancialTransactionSnapshot transaction = state.FinancialJournal.Capture().Entries[0];
			Assert.AreEqual(FinancialTransactionType.Expense, transaction.Type);
			Assert.AreEqual(-500, transaction.WalletDeltaCents);
		}

		[Test]
		public void LongAction_CrossingThreeMonthsAccruesInterestOncePerMonth()
		{
			GameState state = NewGame();
			bool deposited = state.Bank.TryDeposit(Money.FromCents(10000));
			state.Bank.BeginMonth();
			ContentId actionId = ContentId.Create("test.action.three_months");
			int durationMinutes = 3 * 30 * GameCalendar.MinutesPerDay;
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.name",
				durationMinutes,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0),
				0,
				"always");
			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				new ContentCatalog<ActionDefinition>(new[] { action }));
			PerformActionCommand command = new PerformActionCommand(actionId, durationMinutes, Guid.NewGuid());

			CommandResult result = handler.Handle(command);

			Assert.IsTrue(deposited);
			Assert.IsTrue(result.Succeeded, result.ToString());
			Assert.AreEqual(480 + durationMinutes, state.Clock.TotalMinutes);
			Assert.AreEqual(10151, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(10151, state.Bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(3, state.Bank.LastInterestMonth);
			FinancialJournalSnapshot journal = state.FinancialJournal.Capture();
			FinancialTransactionSnapshot[] interestEntries = new FinancialTransactionSnapshot[journal.Entries.Count];
			for (int index = 0; index < interestEntries.Length; index++)
			{
				interestEntries[index] = journal.Entries[index];
			}

			Assert.AreEqual(3, interestEntries.Length);
			Assert.AreEqual("bank.interest.1", interestEntries[0].OperationId);
			Assert.AreEqual("bank.interest.2", interestEntries[1].OperationId);
			Assert.AreEqual("bank.interest.3", interestEntries[2].OperationId);
			Assert.AreEqual(51, interestEntries[2].DepositDeltaCents);

			CommandResult replay = handler.Handle(command);

			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(10151, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(3, state.Bank.LastInterestMonth);
			Assert.AreEqual(3, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void LongAction_InterestOverflow_RestoresBankAndClock()
		{
			GameState state = NewGame();
			state.Bank.Restore(new BankAccountSnapshot(Money.FromCents(long.MaxValue), Money.FromCents(long.MaxValue)));
			ContentId actionId = ContentId.Create("test.action.month_overflow");
			int durationMinutes = 30 * GameCalendar.MinutesPerDay;
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.name",
				durationMinutes,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 0, 0, 0),
				0,
				"always");
			ActionCommandHandler handler = new ActionCommandHandler(
				state,
				new ContentCatalog<ActionDefinition>(new[] { action }));
			PerformActionCommand command = new PerformActionCommand(actionId, durationMinutes, Guid.NewGuid());

			Assert.Throws<System.OverflowException>(() => handler.Handle(command));

			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(long.MaxValue, state.Bank.DepositBalance.Cents);
			Assert.AreEqual(long.MaxValue, state.Bank.MinimumBalanceThisMonth.Cents);
			Assert.AreEqual(0, state.Bank.LastInterestMonth);
			Assert.AreEqual(80, state.Character.Satiety);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void SuccessfulPaidAction_ChargesExactlyOnce()
		{
			GameState state = NewGame();
			CountingStep step = new CountingStep();
			ActionCommandHandler handler = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { step });

			handler.Handle(new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid()));

			Assert.AreEqual(14500, state.Character.MoneyMinor);
			Assert.AreEqual(1, step.Calls);
			Assert.AreEqual(1, state.FinancialJournal.Capture().Entries.Count);
		}

		[Test]
		public void Refusal_BeforeStart_NeverRunsEffectSteps()
		{
			GameState state = GameState.StartNew(new StartingConfig(100, 0, 0, 80, 85, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 7);
			CountingStep step = new CountingStep();
			ActionCommandHandler handler = new ActionCommandHandler(state, PaidCatalog(), new IActionStep[] { step });

			CommandResult result = handler.Handle(new PerformActionCommand(ContentId.Create("test.action.paid"), 60, Guid.NewGuid()));

			Assert.AreEqual(RequirementFailure.NotEnoughMoney, result.Failure);
			Assert.AreEqual(0, step.Calls);
			Assert.AreEqual(100, state.Character.MoneyMinor);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.IsEmpty(state.FinancialJournal.Capture().Entries);
		}

		[Test]
		public void Snapshot_CaptureAndRestore_RoundTripsFractionalSatiety()
		{
			GameState state = NewGame();

			state.Character.DecaySatiety(10, 3);

			GameStateSnapshot snapshot = state.Capture();

			state.Character.DecaySatiety(500, 3);
			state.Clock.Advance(500);
			state.Random.Next(10);
			state.Restore(snapshot);

			Assert.AreEqual(80, state.Character.Satiety);
			Assert.AreEqual(30, state.Character.SatietyRemainder);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
		}

		[Test]
		public void Restore_NegativeMinute_IsRefused()
		{
			GameState state = NewGame();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.Clock.Restore(-1));
		}
	}
}
