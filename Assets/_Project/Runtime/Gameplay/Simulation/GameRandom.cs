using System;

namespace CareerXP
{
	public sealed class GameRandom
	{
		private const ulong Increment = 0x9E3779B97F4A7C15UL;

		private ulong _state;

		private GameRandom(ulong state)
		{
			_state = state;
		}

		public ulong State
		{
			get { return _state; }
		}

		public void Restore(ulong state)
		{
			_state = state;
		}

		public static GameRandom FromSeed(long seed)
		{
			return new GameRandom(unchecked((ulong)seed));
		}

		public static GameRandom FromState(ulong state)
		{
			return new GameRandom(state);
		}

		public ulong NextUInt64()
		{
			unchecked
			{
				_state += Increment;

				ulong z = _state;

				z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
				z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;

				return z ^ (z >> 31);
			}
		}

		public int Next(int maxExclusive)
		{
			if (maxExclusive <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "maxExclusive must be positive");
			}

			ulong bound = (ulong)maxExclusive;
			ulong limit = ulong.MaxValue - ulong.MaxValue % bound - 1;
			ulong value = NextUInt64();

			while (value > limit)
			{
				value = NextUInt64();
			}

			return (int)(value % bound);
		}

		public int Range(int minInclusive, int maxExclusive)
		{
			if (maxExclusive <= minInclusive)
			{
				throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "maxExclusive must be greater than minInclusive");
			}

			long span = (long)maxExclusive - minInclusive;

			if (span > int.MaxValue)
			{
				throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "the range is wider than int.MaxValue");
			}

			return minInclusive + Next((int)span);
		}

		public bool Chance(int basisPoints)
		{
			if (basisPoints < 0 || basisPoints > 10000)
			{
				throw new ArgumentOutOfRangeException(nameof(basisPoints), basisPoints, "basisPoints must be between 0 and 10000");
			}

			return Next(10000) < basisPoints;
		}
	}
}
