using System;

namespace CareerXP
{
	public sealed class GameState
	{
		private int _pcRating;
		private readonly PcEquipmentState _equipment;
		private readonly SoftwareState _software;
		private readonly CourseState _courses;
		private readonly BankAccount _bank;
		private readonly FinancialJournal _financialJournal;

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
			FinancialJournalSnapshot financialJournal = null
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
				_financialJournal.Capture());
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

			Clock.Restore(snapshot.Minute);
			Random.Restore(snapshot.RandomState);
			_pcRating = snapshot.PcRating;
			Career.Restore(snapshot.Career);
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
