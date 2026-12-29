using System;

namespace CareerXP
{
	public enum KarmaStatus
	{
		Lawbreaker,
		Unreliable,
		Citizen,
		Reliable,
		Exemplary
	}

	public readonly struct GameSnapshot
	{
		internal GameSnapshot(GameStateSnapshot state)
			: this(state, Guid.Empty, 0)
		{
		}

		internal GameSnapshot(GameStateSnapshot state, Guid sessionId, long revision, WorldMarket market = null)
		{
			SessionId = sessionId;
			Revision = revision;
			TotalMinutes = state.Minute;
			MoneyMinor = state.Character.Money.Cents;
			Xp = state.Character.Xp;
			Karma = state.Character.Karma;
			Satiety = state.Character.Satiety;
			SatietyRemainder = state.Character.SatietyRemainder;
			Energy = state.Character.Energy;
			PcRating = state.PcRating;
			FinancialJournal = ItemEraNameResolver.Resolve(market, state.FinancialJournal);
			KarmaStatus = GetKarmaStatus(Karma);
		}

		public long TotalMinutes { get; }

		public Guid SessionId { get; }

		public long Revision { get; }

		public long MoneyMinor { get; }

		public long Xp { get; }

		public int Karma { get; }

		public int Satiety { get; }

		public int SatietyRemainder { get; }

		public int Energy { get; }

		public int PcRating { get; }

		public FinancialJournalSnapshot FinancialJournal { get; }

		public KarmaStatus KarmaStatus { get; }

		private static KarmaStatus GetKarmaStatus(int karma)
		{
			if (karma < -30)
			{
				return KarmaStatus.Lawbreaker;
			}

			if (karma < 0)
			{
				return KarmaStatus.Unreliable;
			}

			if (karma < 30)
			{
				return KarmaStatus.Citizen;
			}

			if (karma < 70)
			{
				return KarmaStatus.Reliable;
			}

			return KarmaStatus.Exemplary;
		}
	}
}