using System;
using System.Collections.Generic;

namespace CareerXP
{
	public enum FinancialTransactionType
	{
		Income,
		Expense,
		BankDeposit,
		BankWithdrawal,
		Interest,
		UnpaidRent
	}

	public readonly struct FinancialTransactionSnapshot
	{
		public FinancialTransactionSnapshot(
			string operationId,
			FinancialTransactionType type,
			string sourceKey,
			long minute,
			long amountCents,
			long walletDeltaCents,
			long depositDeltaCents)
		{
			if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 128)
			{
				throw new ArgumentException("Operation id must contain between 1 and 128 characters", nameof(operationId));
			}

			if (!Enum.IsDefined(typeof(FinancialTransactionType), type))
			{
				throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported financial transaction type");
			}

			if (string.IsNullOrWhiteSpace(sourceKey) || sourceKey.Length > 256)
			{
				throw new ArgumentException("Source key must contain between 1 and 256 characters", nameof(sourceKey));
			}

			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			bool isUnpaidRent = type == FinancialTransactionType.UnpaidRent;

			if (amountCents <= 0
				|| !isUnpaidRent && walletDeltaCents == 0 && depositDeltaCents == 0
				|| isUnpaidRent && (walletDeltaCents != 0 || depositDeltaCents != 0)
				|| walletDeltaCents == long.MinValue || depositDeltaCents == long.MinValue)
			{
				throw new ArgumentOutOfRangeException(nameof(amountCents), amountCents, "A transaction must have a positive amount and valid balance changes");
			}

			long walletMagnitude = walletDeltaCents < 0 ? -walletDeltaCents : walletDeltaCents;
			long depositMagnitude = depositDeltaCents < 0 ? -depositDeltaCents : depositDeltaCents;

			if (!isUnpaidRent && amountCents != Math.Max(walletMagnitude, depositMagnitude))
			{
				throw new ArgumentException("Amount must match the largest account balance change", nameof(amountCents));
			}

			OperationId = operationId;
			Type = type;
			SourceKey = sourceKey;
			Minute = minute;
			AmountCents = amountCents;
			WalletDeltaCents = walletDeltaCents;
			DepositDeltaCents = depositDeltaCents;
		}

		public string OperationId { get; }

		public FinancialTransactionType Type { get; }

		public string SourceKey { get; }

		public long Minute { get; }

		public long AmountCents { get; }

		public long WalletDeltaCents { get; }

		public long DepositDeltaCents { get; }
	}

	public sealed class FinancialJournalSnapshot
	{
		private readonly IReadOnlyList<FinancialTransactionSnapshot> _entries;

		public FinancialJournalSnapshot(IReadOnlyList<FinancialTransactionSnapshot> entries)
		{
			if (entries == null)
			{
				throw new ArgumentNullException(nameof(entries));
			}

			if (entries.Count > FinancialJournal.MaximumEntries)
			{
				throw new ArgumentOutOfRangeException(nameof(entries), entries.Count, "The financial journal exceeds its capacity");
			}

			List<FinancialTransactionSnapshot> copy = new List<FinancialTransactionSnapshot>(entries.Count);
			HashSet<string> operationIds = new HashSet<string>(StringComparer.Ordinal);

			for (int index = 0; index < entries.Count; index++)
			{
				FinancialTransactionSnapshot entry = entries[index];

				if (string.IsNullOrWhiteSpace(entry.OperationId) || !operationIds.Add(entry.OperationId))
				{
					throw new ArgumentException("Financial journal operation ids must be present and unique", nameof(entries));
				}

				copy.Add(entry);
			}

			_entries = copy.AsReadOnly();
		}

		public IReadOnlyList<FinancialTransactionSnapshot> Entries
		{
			get { return _entries; }
		}

		public static FinancialJournalSnapshot Empty
		{
			get { return new FinancialJournalSnapshot(new FinancialTransactionSnapshot[0]); }
		}
	}

	public sealed class FinancialJournal
	{
		public const int MaximumEntries = 256;

		private readonly List<FinancialTransactionSnapshot> _entries;

		public FinancialJournal(FinancialJournalSnapshot snapshot = null)
		{
			_entries = snapshot == null
				? new List<FinancialTransactionSnapshot>()
				: new List<FinancialTransactionSnapshot>(snapshot.Entries);
		}

		public FinancialJournalSnapshot Capture()
		{
			return new FinancialJournalSnapshot(_entries);
		}

		public bool ContainsOperationId(string operationId)
		{
			if (string.IsNullOrWhiteSpace(operationId))
			{
				return false;
			}

			foreach (FinancialTransactionSnapshot entry in _entries)
			{
				if (string.Equals(entry.OperationId, operationId, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}

		public bool ContainsOperationId(Guid operationId)
		{
			return operationId != Guid.Empty && ContainsOperationId(operationId.ToString("N"));
		}

		public bool Record(FinancialTransactionSnapshot entry)
		{
			if (ContainsOperationId(entry.OperationId))
			{
				return false;
			}

			if (_entries.Count == MaximumEntries)
			{
				_entries.RemoveAt(0);
			}

			_entries.Add(entry);

			return true;
		}

		public void Restore(FinancialJournalSnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			_entries.Clear();
			_entries.AddRange(snapshot.Entries);
		}
	}
}