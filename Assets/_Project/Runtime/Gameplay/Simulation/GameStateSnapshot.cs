using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public readonly struct GameStateSnapshot
	{
		private readonly ReadOnlyCollection<Guid> _processedOperationIds;
		private readonly ReadOnlyCollection<Guid> _worldChoiceOperationIds;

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
			FinancialJournalSnapshot financialJournal = null,
			HousingSnapshot housing = null,
			TransportSnapshot transport = null,
			BusinessSnapshot businesses = null,
			CorporationSnapshot corporation = null,
			IReadOnlyCollection<Guid> processedOperationIds = null,
			IReadOnlyCollection<Guid> worldChoiceOperationIds = null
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
			Housing = housing ?? HousingSnapshot.Starting;
			Transport = transport ?? TransportSnapshot.Empty;
			Businesses = businesses ?? BusinessSnapshot.Empty;
			Corporation = corporation ?? CorporationSnapshot.Empty;
			Guid[] operationIds = new Guid[processedOperationIds != null ? processedOperationIds.Count : 0];
			HashSet<Guid> uniqueOperationIds = new HashSet<Guid>();
			int index = 0;

			if (processedOperationIds != null)
			{
				foreach (Guid operationId in processedOperationIds)
				{
					if (operationId == Guid.Empty || !uniqueOperationIds.Add(operationId))
					{
						throw new ArgumentException("Processed operation ids must be unique and non-empty", nameof(processedOperationIds));
					}

					operationIds[index] = operationId;
					index++;
				}
			}

			_processedOperationIds = Array.AsReadOnly(operationIds);
			Guid[] worldChoiceIds = new Guid[worldChoiceOperationIds != null ? worldChoiceOperationIds.Count : 0];
			int worldChoiceIndex = 0;

			if (worldChoiceOperationIds != null)
			{
				foreach (Guid operationId in worldChoiceOperationIds)
				{
					if (operationId == Guid.Empty || !uniqueOperationIds.Add(operationId))
					{
						throw new ArgumentException("World choice operation ids must be unique and non-empty", nameof(worldChoiceOperationIds));
					}

					worldChoiceIds[worldChoiceIndex] = operationId;
					worldChoiceIndex++;
				}
			}

			_worldChoiceOperationIds = Array.AsReadOnly(worldChoiceIds);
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

		public HousingSnapshot Housing { get; }

		public TransportSnapshot Transport { get; }

		public BusinessSnapshot Businesses { get; }

		public CorporationSnapshot Corporation { get; }

		public IReadOnlyList<Guid> ProcessedOperationIds
		{
			get { return _processedOperationIds ?? Array.AsReadOnly(new Guid[0]); }
		}

		public IReadOnlyList<Guid> WorldChoiceOperationIds
		{
			get { return _worldChoiceOperationIds ?? Array.AsReadOnly(new Guid[0]); }
		}
	}
}
