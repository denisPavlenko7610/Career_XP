namespace CareerXP
{
	public readonly struct GameStateSnapshot
	{
		public GameStateSnapshot(
			CharacterSnapshot character,
			long minute,
			ulong randomState,
			int pcRating = StartingConfig.DefaultPcRating,
			CareerProgressionSnapshot career = null,
			PcEquipmentSnapshot equipment = null,
			SoftwareSnapshot software = null,
			CourseSnapshot courses = null,
			BankAccountSnapshot bank = null,
			FinancialJournalSnapshot financialJournal = null
		)
		{
			if (pcRating < 0 || pcRating > StartingConfig.MaximumPcRating)
			{
				throw new System.ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating is outside the supported range");
			}

			Character = character;
			Minute = minute;
			RandomState = randomState;
			PcRating = pcRating;
			Career = career ?? CareerProgressionSnapshot.Starting;
			Equipment = equipment;
			Software = software;
			Courses = courses;
			Bank = bank;
			FinancialJournal = financialJournal ?? FinancialJournalSnapshot.Empty;
		}

		public CharacterSnapshot Character { get; }

		public long Minute { get; }

		public ulong RandomState { get; }

		public int PcRating { get; }

		public CareerProgressionSnapshot Career { get; }

		public PcEquipmentSnapshot Equipment { get; }

		public SoftwareSnapshot Software { get; }

		public CourseSnapshot Courses { get; }

		public BankAccountSnapshot Bank { get; }

		public FinancialJournalSnapshot FinancialJournal { get; }
	}
}
