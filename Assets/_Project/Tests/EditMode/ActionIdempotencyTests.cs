using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using NUnit.Framework;
using RD.Save;

namespace CareerXP.Tests
{
	public sealed class ActionIdempotencyTests
	{
		private sealed class ReentrantStep : IActionStep
		{
			public ActionCommandHandler Handler { get; set; }

			public CommandResult Inner { get; private set; }

			public void Apply(GameState state, ActionDefinition action)
			{
				Inner = Handler.Handle(new PerformActionCommand(action.Id, action.DurationMinutes, Guid.NewGuid()));
			}
		}

		private sealed class FailingStep : IActionStep
		{
			public void Apply(GameState state, ActionDefinition action)
			{
				throw new InvalidOperationException("injected failure");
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

		private static GameState NewGame(int energy = 85)
		{
			return GameState.StartNew(new StartingConfig(15000, 0, 0, 80, energy, 480), NeedsConfigLoader.Load(Read), GameCalendarLoader.Load(Read), 1);
		}

		private static PerformActionCommand Study(Guid operationId)
		{
			ActionDefinition study = Catalog.Actions.Get(ContentId.Create("classic.action.study"));

			return new PerformActionCommand(study.Id, study.DurationMinutes, operationId);
		}

		[Test]
		public void DoubleTap_SameOperationId_RewardsOnce()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			Guid operation = Guid.NewGuid();

			CommandResult first = handler.Handle(Study(operation));
			CommandResult second = handler.Handle(Study(operation));

			Assert.IsTrue(first.Succeeded);
			Assert.IsFalse(first.IsReplay);
			Assert.IsTrue(second.Succeeded);
			Assert.IsTrue(second.IsReplay);
			Assert.AreEqual(first.MinuteAfter, second.MinuteAfter);
			Assert.AreEqual(12, state.Character.Xp);
			Assert.AreEqual(540, state.Clock.TotalMinutes);
			Assert.AreEqual(1, state.Log.Count);
		}

		[Test]
		public void ManyRepeats_SameOperationId_ApplyOnce()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			Guid operation = Guid.NewGuid();

			for (int i = 0; i < 10; i++)
			{
				handler.Handle(Study(operation));
			}

			Assert.AreEqual(12, state.Character.Xp);
		}

		[Test]
		public void ProcessedOperations_AfterTwentyThousandRecords_KeepOnlyLatest1024()
		{
			GameState state = NewGame();
			OperationLedger ledger = new OperationLedger(state);
			Guid firstOperationId = Guid.NewGuid();
			Guid latestOperationId = firstOperationId;

			for (int index = 0; index < 20000; index++)
			{
				latestOperationId = index == 0 ? firstOperationId : Guid.NewGuid();
				ledger.Record(latestOperationId, CommandResult.Success(state.Clock.TotalMinutes));
			}

			Assert.AreEqual(1024, state.Capture().ProcessedOperationIds.Count);
			Assert.IsFalse(state.HasProcessedOperation(firstOperationId));
			Assert.IsTrue(state.HasProcessedOperation(latestOperationId));

			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			Guid freshOperationId = Guid.NewGuid();
			CommandResult first = handler.Handle(Study(freshOperationId));
			long xpAfterFirst = state.Character.Xp;
			CommandResult replay = handler.Handle(Study(freshOperationId));
			GameStateSnapshot snapshot = state.Capture();
			SaveData saveData = new SaveData();
			saveData.processedOperationIds = new string[snapshot.ProcessedOperationIds.Count];

			for (int index = 0; index < snapshot.ProcessedOperationIds.Count; index++)
			{
				saveData.processedOperationIds[index] = snapshot.ProcessedOperationIds[index].ToString("N");
			}

			string serializedSave = new UnityJsonSaveSerializer().Serialize(saveData);

			Assert.IsTrue(first.Succeeded);
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(xpAfterFirst, state.Character.Xp);
			Assert.AreEqual(1024, snapshot.ProcessedOperationIds.Count);
			Assert.Less(serializedSave.Length, 40000);
		}

		[Test]
		public void Ledger_ReplaysSuccessfulOperationAfterCapacityEvictionAndSnapshotRestore()
		{
			GameState state = NewGame();
			OperationLedger ledger = new OperationLedger(state);
			Guid successfulOperationId = Guid.NewGuid();
			Guid refusedOperationId = Guid.NewGuid();
			ledger.Record(successfulOperationId, CommandResult.Success(state.Clock.TotalMinutes, 100, 5));
			ledger.Record(
				refusedOperationId,
				CommandResult.Refused(
					CommandStatus.CourseNotOwned,
					RequirementFailure.None,
					ContentId.Create("test.course.refused"),
					state.Clock.TotalMinutes));

			for (int index = 0; index < OperationLedger.DefaultCapacity; index++)
			{
				ledger.Record(Guid.NewGuid(), CommandResult.Success(state.Clock.TotalMinutes));
			}

			Assert.AreEqual(OperationLedger.DefaultCapacity, ledger.Count);
			Assert.AreEqual(OperationLedger.DefaultCapacity + 1, state.Capture().ProcessedOperationIds.Count);
			Assert.Throws<ArgumentException>(() => ledger.Record(Guid.Empty, CommandResult.Success(state.Clock.TotalMinutes)));

			GameState restoredState = NewGame();
			restoredState.Restore(state.Capture());
			OperationLedger restoredLedger = new OperationLedger(restoredState);

			Assert.IsTrue(restoredLedger.TryGet(successfulOperationId, out CommandResult replay));
			Assert.IsTrue(replay.IsReplay);
			Assert.AreEqual(0, replay.MoneyDeltaMinor);
			Assert.AreEqual(0, replay.XpDelta);
			Assert.IsFalse(restoredLedger.TryGet(refusedOperationId, out CommandResult refused));
		}

		[Test]
		public void DifferentOperationIds_AreSeparateCommands()
		{
			GameState state = NewGame();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);

			handler.Handle(Study(Guid.NewGuid()));
			handler.Handle(Study(Guid.NewGuid()));

			Assert.AreEqual(24, state.Character.Xp);
		}

		[Test]
		public void RepeatedRefusal_ReturnsSameRefusalWithoutLoggingAgain()
		{
			GameState state = NewGame(energy: 10);
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions);
			ActionDefinition work = Catalog.Actions.Get(ContentId.Create("classic.action.work_1"));
			PerformActionCommand command = new PerformActionCommand(work.Id, work.DurationMinutes, Guid.NewGuid());

			CommandResult first = handler.Handle(command);
			CommandResult second = handler.Handle(command);

			Assert.AreEqual(RequirementFailure.EnergyTooLow, first.Failure);
			Assert.IsTrue(second.IsReplay);
			Assert.AreEqual(first.Failure, second.Failure);
			Assert.AreEqual(1, state.Log.Count);
		}

		[Test]
		public void EmptyOperationId_IsRefusedAndChangesNothing()
		{
			GameState state = NewGame();

			CommandResult result = new ActionCommandHandler(state, Catalog.Actions).Handle(Study(Guid.Empty));

			Assert.AreEqual(CommandStatus.InvalidOperation, result.Status);
			Assert.AreEqual(480, state.Clock.TotalMinutes);
			Assert.AreEqual(0, state.Character.Xp);
		}

		[Test]
		public void ReentrantCall_WhileBusy_IsRefusedAndRewardsOnce()
		{
			GameState state = NewGame();
			ReentrantStep step = new ReentrantStep();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions, new IActionStep[] { step });

			step.Handler = handler;

			CommandResult outer = handler.Handle(Study(Guid.NewGuid()));

			Assert.IsTrue(outer.Succeeded);
			Assert.AreEqual(CommandStatus.Busy, step.Inner.Status);
			Assert.AreEqual(12, state.Character.Xp);
			Assert.IsFalse(handler.IsBusy);
		}

		[Test]
		public void BusyRefusal_IsNotRememberedSoRetryWorks()
		{
			GameState state = NewGame();
			ReentrantStep step = new ReentrantStep();
			ActionCommandHandler handler = new ActionCommandHandler(state, Catalog.Actions, new IActionStep[] { step });
			Guid retry = Guid.NewGuid();

			step.Handler = handler;
			handler.Handle(Study(Guid.NewGuid()));

			ActionCommandHandler plain = new ActionCommandHandler(state, Catalog.Actions);
			CommandResult result = plain.Handle(Study(retry));

			Assert.IsTrue(result.Succeeded);
			Assert.IsFalse(result.IsReplay);
		}

		[Test]
		public void ThrownFailure_ReleasesBusyFlagAndIsNotRemembered()
		{
			GameState state = NewGame();
			OperationLedger ledger = new OperationLedger();
			ActionCommandHandler failing = new ActionCommandHandler(state, Catalog.Actions, new IActionStep[] { new FailingStep() }, ledger);
			Guid operation = Guid.NewGuid();

			Assert.Throws<InvalidOperationException>(() => failing.Handle(Study(operation)));
			Assert.IsFalse(failing.IsBusy);
			Assert.AreEqual(0, ledger.Count);

			CommandResult retry = new ActionCommandHandler(state, Catalog.Actions, null, ledger).Handle(Study(operation));

			Assert.IsTrue(retry.Succeeded);
			Assert.IsFalse(retry.IsReplay);
			Assert.AreEqual(12, state.Character.Xp);
		}

		[Test]
		public void Ledger_OverCapacity_ForgetsOldestOperation()
		{
			OperationLedger ledger = new OperationLedger(2);
			Guid a = Guid.NewGuid();
			Guid b = Guid.NewGuid();
			Guid c = Guid.NewGuid();

			ledger.Record(a, CommandResult.Success(1));
			ledger.Record(b, CommandResult.Success(2));
			ledger.Record(c, CommandResult.Success(3));

			Assert.AreEqual(2, ledger.Count);
			Assert.IsFalse(ledger.TryGet(a, out CommandResult _));
			Assert.IsTrue(ledger.TryGet(c, out CommandResult last));
			Assert.AreEqual(3, last.MinuteAfter);
		}

		[Test]
		public void Ledger_InvalidArguments_AreRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new OperationLedger(0));
			Assert.Throws<ArgumentException>(() => new OperationLedger().Record(Guid.Empty, CommandResult.Success(0)));
		}

		[Test]
		public void Ledger_RecordingSameIdTwice_KeepsFirstResult()
		{
			OperationLedger ledger = new OperationLedger();
			Guid id = Guid.NewGuid();

			ledger.Record(id, CommandResult.Success(10));
			ledger.Record(id, CommandResult.Success(99));

			ledger.TryGet(id, out CommandResult stored);

			Assert.AreEqual(10, stored.MinuteAfter);
			Assert.AreEqual(1, ledger.Count);
		}
	}
}
