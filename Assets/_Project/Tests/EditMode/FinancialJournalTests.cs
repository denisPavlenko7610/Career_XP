using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class FinancialJournalTests
	{
		private static FinancialTransactionSnapshot CreateSnapshot(
			string operationId = "operation-1",
			FinancialTransactionType type = FinancialTransactionType.Income,
			string sourceKey = "test.source",
			long minute = 0,
			long amountCents = 100,
			long walletDeltaCents = 100,
			long depositDeltaCents = 0)
		{
			return new FinancialTransactionSnapshot(
				operationId,
				type,
				sourceKey,
				minute,
				amountCents,
				walletDeltaCents,
				depositDeltaCents);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" \t")]
		public void FinancialTransactionSnapshot_InvalidOperationId_ThrowsArgumentException(string operationId)
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateSnapshot(operationId: operationId));

			Assert.AreEqual("operationId", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_OperationIdAboveMaximumLength_ThrowsArgumentException()
		{
			string operationId = new string('o', 129);
			ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateSnapshot(operationId: operationId));

			Assert.AreEqual("operationId", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_UndefinedType_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSnapshot(type: (FinancialTransactionType)999));

			Assert.AreEqual("type", exception.ParamName);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" \t")]
		public void FinancialTransactionSnapshot_InvalidSourceKey_ThrowsArgumentException(string sourceKey)
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateSnapshot(sourceKey: sourceKey));

			Assert.AreEqual("sourceKey", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_SourceKeyAboveMaximumLength_ThrowsArgumentException()
		{
			string sourceKey = new string('s', 257);
			ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateSnapshot(sourceKey: sourceKey));

			Assert.AreEqual("sourceKey", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_NegativeMinute_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => CreateSnapshot(minute: -1));

			Assert.AreEqual("minute", exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void FinancialTransactionSnapshot_NonPositiveAmount_ThrowsArgumentOutOfRangeException(long amountCents)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSnapshot(amountCents: amountCents));

			Assert.AreEqual("amountCents", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_ZeroBalanceChanges_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSnapshot(walletDeltaCents: 0, depositDeltaCents: 0));

			Assert.AreEqual("amountCents", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_UnpaidRentAllowsZeroBalanceChanges()
		{
			FinancialTransactionSnapshot snapshot = CreateSnapshot(
				type: FinancialTransactionType.UnpaidRent,
				amountCents: 25,
				walletDeltaCents: 0,
				depositDeltaCents: 0);

			Assert.AreEqual(FinancialTransactionType.UnpaidRent, snapshot.Type);
			Assert.AreEqual(25, snapshot.AmountCents);
			Assert.AreEqual(0, snapshot.WalletDeltaCents);
			Assert.AreEqual(0, snapshot.DepositDeltaCents);
		}

		[Test]
		public void FinancialTransactionSnapshot_UnpaidRentWithBalanceChange_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSnapshot(
					type: FinancialTransactionType.UnpaidRent,
					walletDeltaCents: 1,
					depositDeltaCents: 0));

			Assert.AreEqual("amountCents", exception.ParamName);
		}

		[TestCase(long.MinValue, 0L)]
		[TestCase(0L, long.MinValue)]
		public void FinancialTransactionSnapshot_MinimumBalanceDelta_ThrowsArgumentOutOfRangeException(
			long walletDeltaCents,
			long depositDeltaCents)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => CreateSnapshot(walletDeltaCents: walletDeltaCents, depositDeltaCents: depositDeltaCents));

			Assert.AreEqual("amountCents", exception.ParamName);
		}

		[TestCase(99L)]
		[TestCase(101L)]
		public void FinancialTransactionSnapshot_AmountDoesNotMatchLargestBalanceChange_ThrowsArgumentException(long amountCents)
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => CreateSnapshot(amountCents: amountCents, walletDeltaCents: 100));

			Assert.AreEqual("amountCents", exception.ParamName);
		}

		[Test]
		public void FinancialTransactionSnapshot_ValidValues_CreatesSnapshot()
		{
			FinancialTransactionSnapshot snapshot = CreateSnapshot(
				operationId: "o",
				type: FinancialTransactionType.Income,
				sourceKey: "s",
				minute: 0,
				amountCents: 1,
				walletDeltaCents: 1);

			Assert.AreEqual("o", snapshot.OperationId);
			Assert.AreEqual(FinancialTransactionType.Income, snapshot.Type);
			Assert.AreEqual("s", snapshot.SourceKey);
			Assert.AreEqual(0, snapshot.Minute);
			Assert.AreEqual(1, snapshot.AmountCents);
			Assert.AreEqual(1, snapshot.WalletDeltaCents);
			Assert.AreEqual(0, snapshot.DepositDeltaCents);
		}

		[Test]
		public void FinancialTransactionSnapshot_MaximumIdentifierLengths_AreAccepted()
		{
			string operationId = new string('o', 128);
			string sourceKey = new string('s', 256);
			FinancialTransactionSnapshot snapshot = CreateSnapshot(
				operationId: operationId,
				type: FinancialTransactionType.BankDeposit,
				sourceKey: sourceKey,
				minute: 0,
				amountCents: 1,
				walletDeltaCents: -1,
				depositDeltaCents: 1);

			Assert.AreEqual(operationId, snapshot.OperationId);
			Assert.AreEqual(sourceKey, snapshot.SourceKey);
		}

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