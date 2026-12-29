namespace CareerXP.Presentation
{
	public enum RoomOptionKind
	{
		Work,
		Gig,
		Food,
		Rest,
		Course,
		CourseBuy,
		Part,
		Software,
		Promotion,
		Deposit,
		Withdraw,
		Housing,
		HousingSale,
		Transport,
		TransportSale,
		Business,
		BusinessUpgrade,
		Tournament,
		Goods
	}

	public sealed class RoomOption
	{
		public RoomOption(
			ContentId id,
			RoomOptionKind kind,
			string nameKey,
			string picture,
			int durationMinutes,
			long moneyDeltaMinor,
			int xp,
			int energyDelta,
			int satietyDelta,
			bool isAvailable,
			RequirementFailure failure,
			float progress = -1f,
			string reasonKey = null,
			int ratingBefore = 0,
			int ratingAfter = 0,
			long monthlyMinor = 0,
			int effectBps = 0,
			int level = 0,
			int maxLevel = 0,
			string actionKey = null,
			int requiredRating = 0,
			int demandBps = RewardCalculator.NeutralMultiplierBps,
			bool isTemporary = false,
			bool isOwned = false,
			string groupKey = null,
			int tier = 0,
			int fromYear = 0,
			int unlockCount = 0)
		{
			IsOwned = isOwned;
			GroupKey = groupKey;
			Tier = tier;
			FromYear = fromYear;
			UnlockCount = unlockCount;
			DemandBps = demandBps;
			IsTemporary = isTemporary;
			MonthlyMinor = monthlyMinor;
			EffectBps = effectBps;
			Level = level;
			MaxLevel = maxLevel;
			ActionKey = actionKey;
			RequiredRating = requiredRating;
			Progress = progress;
			ReasonKey = reasonKey;
			RatingBefore = ratingBefore;
			RatingAfter = ratingAfter;
			Id = id;
			Kind = kind;
			NameKey = nameKey;
			Picture = picture;
			DurationMinutes = durationMinutes;
			MoneyDeltaMinor = moneyDeltaMinor;
			Xp = xp;
			EnergyDelta = energyDelta;
			SatietyDelta = satietyDelta;
			IsAvailable = isAvailable;
			Failure = failure;
		}

		public ContentId Id { get; }

		public RoomOptionKind Kind { get; }

		public string NameKey { get; }

		public string Picture { get; }

		public int DurationMinutes { get; }

		public long MoneyDeltaMinor { get; }

		public int Xp { get; }

		public int EnergyDelta { get; }

		public int SatietyDelta { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }

		public float Progress { get; }

		public string ReasonKey { get; }

		public int RatingBefore { get; }

		public int RatingAfter { get; }

		public long MonthlyMinor { get; }

		public int EffectBps { get; }

		public int Level { get; }

		public int MaxLevel { get; }

		public string ActionKey { get; }

		public int RequiredRating { get; }

		public int DemandBps { get; }

		public bool IsTemporary { get; }

		public bool IsOwned { get; }

		public string GroupKey { get; }

		public int Tier { get; }

		public int FromYear { get; }

		public int UnlockCount { get; }
	}
}
