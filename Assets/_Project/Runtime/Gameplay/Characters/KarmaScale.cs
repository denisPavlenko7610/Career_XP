using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class KarmaScale
	{
		private readonly KarmaRankDefinition[] _ranks;

		public KarmaScale(IEnumerable<KarmaRankDefinition> ranks)
		{
			if (ranks == null)
			{
				throw new ArgumentNullException(nameof(ranks));
			}

			List<KarmaRankDefinition> sorted = new List<KarmaRankDefinition>(ranks);

			sorted.Sort((a, b) => a.MinKarma.CompareTo(b.MinKarma));

			if (sorted.Count == 0)
			{
				throw new ArgumentException("The karma scale needs at least one status", nameof(ranks));
			}

			int expected = StartingConfig.MinimumKarma;

			foreach (KarmaRankDefinition rank in sorted)
			{
				if (rank.MinKarma != expected)
				{
					string problem = rank.MinKarma < expected ? "overlaps the previous status" : "leaves karma " + expected + " without a status";

					throw DefinitionGuard.Fail(rank.Id, "minKarma", problem);
				}

				expected = rank.MaxKarma + 1;
			}

			if (expected != StartingConfig.MaximumKarma + 1)
			{
				throw new ArgumentException("The karma scale must end at " + StartingConfig.MaximumKarma + ", it ends at " + (expected - 1), nameof(ranks));
			}

			_ranks = sorted.ToArray();
		}

		public IReadOnlyList<KarmaRankDefinition> Ranks
		{
			get { return Array.AsReadOnly(_ranks); }
		}

		public KarmaRankDefinition StatusFor(int karma)
		{
			if (karma < StartingConfig.MinimumKarma || karma > StartingConfig.MaximumKarma)
			{
				throw new ArgumentOutOfRangeException(nameof(karma), karma, "karma must be between " + StartingConfig.MinimumKarma + " and " + StartingConfig.MaximumKarma);
			}

			foreach (KarmaRankDefinition rank in _ranks)
			{
				if (karma <= rank.MaxKarma)
				{
					return rank;
				}
			}

			throw new InvalidOperationException("No status for karma " + karma);
		}
	}
}
