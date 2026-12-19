using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class FinancialJournalTests
	{
		[Test]
		public void Record_RepeatedOperationId_DoesNotAppendDuplicateEntry()
		{
			FinancialJournal journal = new FinancialJournal();
			FinancialTransactionSnapshot entry = new FinancialTransactionSnapshot(
				"operation-1",
				FinancialTransactionType.Income,
				"test.source",
				480,
				250,
				250,
				0);

			bool firstRecord = journal.Record(entry);
			bool repeatedRecord = journal.Record(entry);

			Assert.IsTrue(firstRecord);
			Assert.IsFalse(repeatedRecord);
			Assert.AreEqual(1, journal.Capture().Entries.Count);
		}

		[Test]
		public void Record_ExceedsCapacity_DropsOldestAndRetainsLatest()
		{
			FinancialJournal journal = new FinancialJournal();

			for (int index = 0; index <= FinancialJournal.MaximumEntries; index++)
			{
				string operationId = "operation-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
				journal.Record(new FinancialTransactionSnapshot(
					operationId,
					FinancialTransactionType.Income,
					"test.source",
					index,
					1,
					1,
					0));
			}

			FinancialJournalSnapshot snapshot = journal.Capture();

			Assert.AreEqual(FinancialJournal.MaximumEntries, snapshot.Entries.Count);
			Assert.AreEqual("operation-1", snapshot.Entries[0].OperationId);
			Assert.AreEqual("operation-256", snapshot.Entries[snapshot.Entries.Count - 1].OperationId);
		}

		[Test]
		public void Snapshot_DuplicateOperationIds_AreRejected()
		{
			FinancialTransactionSnapshot entry = new FinancialTransactionSnapshot(
				"operation-1",
				FinancialTransactionType.Expense,
				"test.source",
				480,
				100,
				-100,
				0);

			Assert.Throws<ArgumentException>(() => new FinancialJournalSnapshot(new[] { entry, entry }));
		}
	}
}