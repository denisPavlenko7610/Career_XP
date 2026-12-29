using System;
using System.Collections.Generic;

namespace CareerXP
{
	internal static class ItemEraNameResolver
	{
		private const string NameSuffix = ".name";

		public static string Resolve(WorldMarket market, ContentId itemId, string nameKey, long minute)
		{
			return market == null ? nameKey : market.GetItemNameKey(itemId, nameKey, minute);
		}

		public static FinancialJournalSnapshot Resolve(WorldMarket market, FinancialJournalSnapshot journal)
		{
			if (journal == null)
			{
				throw new ArgumentNullException(nameof(journal));
			}

			if (market == null)
			{
				return journal;
			}

			List<FinancialTransactionSnapshot> entries = new List<FinancialTransactionSnapshot>(journal.Entries.Count);

			foreach (FinancialTransactionSnapshot entry in journal.Entries)
			{
				entries.Add(new FinancialTransactionSnapshot(
					entry.OperationId,
					entry.Type,
					ResolveSourceKey(market, entry),
					entry.Minute,
					entry.AmountCents,
					entry.WalletDeltaCents,
					entry.DepositDeltaCents));
			}

			return new FinancialJournalSnapshot(entries);
		}

		private static string ResolveSourceKey(WorldMarket market, FinancialTransactionSnapshot entry)
		{
			if (!entry.SourceKey.EndsWith(NameSuffix, StringComparison.Ordinal))
			{
				return entry.SourceKey;
			}

			string itemId = entry.SourceKey.Substring(0, entry.SourceKey.Length - NameSuffix.Length);

			return ContentId.TryCreate(itemId, out ContentId id)
				? market.GetItemNameKey(id, entry.SourceKey, entry.Minute)
				: entry.SourceKey;
		}
	}
}
