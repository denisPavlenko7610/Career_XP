using System;

namespace CareerXP
{
	public sealed class GameState
	{
		public GameState(
			CharacterState character,
			GameClock clock,
			GameRandom random,
			CommandLog log,
			NeedsConfig needs,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			Character = character ?? throw new ArgumentNullException(nameof(character));
			Clock = clock ?? throw new ArgumentNullException(nameof(clock));
			Random = random ?? throw new ArgumentNullException(nameof(random));
			Log = log ?? throw new ArgumentNullException(nameof(log));
			Needs = needs ?? throw new ArgumentNullException(nameof(needs));

			if (pcRating < 0 || pcRating > StartingConfig.MaximumPcRating)
			{
				throw new ArgumentOutOfRangeException(nameof(pcRating), pcRating, "pcRating is outside the supported range");
			}

			PcRating = pcRating;
		}

		public CharacterState Character { get; }

		public GameClock Clock { get; }

		public GameRandom Random { get; }

		public CommandLog Log { get; }

		public NeedsConfig Needs { get; }

		public int PcRating { get; private set; }

		public GameStateSnapshot Capture()
		{
			return new GameStateSnapshot(Character.Capture(), Clock.TotalMinutes, Random.State, PcRating);
		}

		public void Restore(GameStateSnapshot snapshot)
		{
			Character.Restore(snapshot.Character);
			Clock.Restore(snapshot.Minute);
			Random.Restore(snapshot.RandomState);
			PcRating = snapshot.PcRating;
		}

		public static GameState StartNew(StartingConfig start, NeedsConfig needs, GameCalendar calendar, long seed)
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
				start.PcRating);
		}
	}
}
