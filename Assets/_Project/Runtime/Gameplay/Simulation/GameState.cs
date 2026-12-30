using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class GameState
	{
		public const int MaximumProcessedOperationIds = 1024;

		private int _pcRating;
		private readonly PcEquipmentState _equipment;
		private readonly SoftwareState _software;
		private readonly CourseState _courses;
		private readonly BankAccount _bank;
		private readonly FinancialJournal _financialJournal;
		private readonly HousingState _housing;
		private readonly TransportState _transport;
		private readonly BusinessState _businesses;
		private readonly CorporationState _corporation;
		private readonly HashSet<Guid> _processedOperationIdLookup = new HashSet<Guid>();
		private Queue<Guid> _processedOperationIds = new Queue<Guid>();
		private readonly HashSet<Guid> _processedWorldChoiceOperationIdLookup = new HashSet<Guid>();
		private readonly List<Guid> _processedWorldChoiceOperationIds = new List<Guid>();

		public GameState(
			CharacterState character,
			GameClock clock,
			GameRandom random,
			CommandLog log,
			NeedsConfig needs,
			int pcRating = StartingConfig.DefaultPcRating,
			PcEquipmentState equipment = null,
			SoftwareState software = null,
			CourseState courses = null,
			FinancialJournalSnapshot financialJournal = null,
			HousingSnapshot housing = null,
			TransportSnapshot transport = null,
			BusinessSnapshot businesses = null,
			CorporationSnapshot corporation = null
		)
		{
			Character = character ?? throw new ArgumentNullException(nameof(character));
			Clock = clock ?? throw new ArgumentNullException(nameof(clock));
			Random = random ?? throw new ArgumentNullException(nameof(random));
			Log = log ?? throw new ArgumentNullException(nameof(log));
			Needs = needs ?? throw new ArgumentNullException(nameof(needs));
			Career = new CareerProgression();
			_equipment = equipment;
			_software = software;
			_courses = courses;
			_bank = new BankAccount(Character.Wallet);
			_financialJournal = new FinancialJournal(financialJournal);
			_housing = new HousingState(housing);
			_transport = new TransportState(transport);
			_businesses = new BusinessState(businesses);
			_corporation = new CorporationState(corporation);

			if (pcRating < 0 || pcRating > StartingConfig.MaximumPcRating)
			{
				throw new ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating is outside the supported range");
			}

			_pcRating = pcRating;
		}

		public CharacterState Character { get; }

		public GameClock Clock { get; }

		public GameRandom Random { get; }

		public CommandLog Log { get; }

		public NeedsConfig Needs { get; }

		public CareerProgression Career { get; }

		public AdRewardState AdRewards { get; } = new AdRewardState();

		public BusinessIncomeState BusinessIncome { get; } = new BusinessIncomeState();

		public GoodsState Goods { get; } = new GoodsState();

		public PcEquipmentState Equipment
		{
			get { return _equipment; }
		}

		public SoftwareState Software
		{
			get { return _software; }
		}

		public CourseState Courses
		{
			get { return _courses; }
		}

		public BankAccount Bank
		{
			get { return _bank; }
		}

		public FinancialJournal FinancialJournal
		{
			get { return _financialJournal; }
		}

		public HousingState Housing
		{
			get { return _housing; }
		}

		public TransportState Transport
		{
			get { return _transport; }
		}

		public BusinessState Businesses
		{
			get { return _businesses; }
		}

		public CorporationState Corporation
		{
			get { return _corporation; }
		}

		public bool HasProcessedOperation(Guid operationId)
		{
			return _processedOperationIdLookup.Contains(operationId)
				|| _processedWorldChoiceOperationIdLookup.Contains(operationId);
		}

		public void RecordProcessedOperation(Guid operationId)
		{
			if (operationId == Guid.Empty)
			{
				throw new ArgumentException("operationId must not be empty", nameof(operationId));
			}

			if (_processedWorldChoiceOperationIdLookup.Contains(operationId))
			{
				return;
			}

			if (_processedOperationIdLookup.Add(operationId))
			{
				_processedOperationIds.Enqueue(operationId);

				while (_processedOperationIds.Count > MaximumProcessedOperationIds)
				{
					_processedOperationIdLookup.Remove(_processedOperationIds.Dequeue());
				}
			}
		}

		public void RecordWorldChoiceOperation(Guid operationId)
		{
			if (operationId == Guid.Empty)
			{
				throw new ArgumentException("operationId must not be empty", nameof(operationId));
			}

			if (_processedOperationIdLookup.Remove(operationId))
			{
				Queue<Guid> retainedOperationIds = new Queue<Guid>();

				while (_processedOperationIds.Count > 0)
				{
					Guid existingOperationId = _processedOperationIds.Dequeue();

					if (existingOperationId != operationId)
					{
						retainedOperationIds.Enqueue(existingOperationId);
					}
				}

				_processedOperationIds = retainedOperationIds;
			}

			if (_processedWorldChoiceOperationIdLookup.Add(operationId))
			{
				_processedWorldChoiceOperationIds.Add(operationId);
			}
		}

		public int PcRating
		{
			get { return _equipment != null ? _equipment.Rating : _pcRating; }
		}

		public GameStateSnapshot Capture()
		{
			return new GameStateSnapshot(
				Character.Capture(),
				Clock.TotalMinutes,
				Random.State,
				PcRating,
				Career.Capture(),
				_equipment != null ? _equipment.Capture() : null,
				_software != null ? _software.Capture() : null,
				_courses != null ? _courses.Capture() : null,
				_bank.Capture(),
				_financialJournal.Capture(),
				_housing.Capture(),
				_transport.Capture(),
				_businesses.Capture(),
				_corporation.Capture(),
				_processedOperationIds,
				_processedWorldChoiceOperationIds);
		}

		public void Restore(GameStateSnapshot snapshot)
		{
			if (snapshot.Equipment != null)
			{
				if (_equipment == null)
				{
					throw new InvalidOperationException("The game state has no equipment catalog");
				}

				_equipment.Restore(snapshot.Equipment);
			}

			if (snapshot.Software != null)
			{
				if (_software == null)
				{
					throw new InvalidOperationException("The game state has no software catalog");
				}

				_software.Restore(snapshot.Software);
			}

			if (snapshot.Courses != null)
			{
				if (_courses == null)
				{
					throw new InvalidOperationException("The game state has no course catalog");
				}

				_courses.Restore(snapshot.Courses);
			}

			Character.Restore(snapshot.Character);

			if (snapshot.Bank != null)
			{
				_bank.Restore(snapshot.Bank);
			}

			_financialJournal.Restore(snapshot.FinancialJournal);
			_housing.Restore(snapshot.Housing);
			_transport.Restore(snapshot.Transport);
			_businesses.Restore(snapshot.Businesses);
			_corporation.Restore(snapshot.Corporation);

			Clock.Restore(snapshot.Minute);
			Random.Restore(snapshot.RandomState);
			_pcRating = snapshot.PcRating;
			Career.Restore(snapshot.Career);
			_processedOperationIds.Clear();
			_processedOperationIdLookup.Clear();
			_processedWorldChoiceOperationIds.Clear();
			_processedWorldChoiceOperationIdLookup.Clear();

			for (int index = 0; index < snapshot.ProcessedOperationIds.Count; index++)
			{
				RecordProcessedOperation(snapshot.ProcessedOperationIds[index]);
			}

			for (int index = 0; index < snapshot.WorldChoiceOperationIds.Count; index++)
			{
				RecordWorldChoiceOperation(snapshot.WorldChoiceOperationIds[index]);
			}
		}

		public static GameState StartNew(
			StartingConfig start,
			NeedsConfig needs,
			GameCalendar calendar,
			long seed,
			PcEquipmentState equipment = null,
			SoftwareState software = null,
			CourseState courses = null)
		{
			if (start == null)
			{
				throw new ArgumentNullException(nameof(start));
			}

			return new GameState(
				CharacterState.StartNew(start),
				new GameClock(calendar, start.StartMinute),
				GameRandom.FromSeed(seed),
				new CommandLog(),
				needs,
				start.PcRating,
				equipment,
				software,
				courses);
		}
	}
}
