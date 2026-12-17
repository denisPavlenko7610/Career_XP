using System;

namespace CareerXP
{
	public sealed class CharacterState
	{
		public const int RemainderUnitsPerPoint = GameCalendar.MinutesPerHour;

		private CharacterState(long moneyMinor, long xp, int karma, int satiety, int energy)
		{
			Wallet = new Wallet(Money.FromCents(moneyMinor));
			Xp = xp;
			Karma = karma;
			Satiety = satiety;
			Energy = energy;
		}

		public Wallet Wallet { get; }

		public long MoneyMinor
		{
			get { return Wallet.Balance.Cents; }
		}

		public long Xp { get; private set; }

		public int Karma { get; private set; }

		public int Satiety { get; private set; }

		public int Energy { get; private set; }

		public int SatietyRemainder { get; private set; }

		public int DecaySatiety(long minutes, int lossPerHour)
		{
			if (minutes < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minutes), minutes, "minutes must not be negative");
			}

			if (lossPerHour < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(lossPerHour), lossPerHour, "lossPerHour must not be negative");
			}

			int before = Satiety;

			if (lossPerHour > 0 && minutes > (long.MaxValue - RemainderUnitsPerPoint) / lossPerHour)
			{
				Satiety = 0;
				SatietyRemainder = 0;

				return before;
			}

			long units = minutes * lossPerHour + SatietyRemainder;
			long lost = units / RemainderUnitsPerPoint;

			if (lost >= Satiety)
			{
				Satiety = 0;
				SatietyRemainder = 0;
			}
			else
			{
				Satiety -= (int)lost;
				SatietyRemainder = (int)(units % RemainderUnitsPerPoint);
			}

			return before - Satiety;
		}

		public int AddKarma(int delta)
		{
			long next = (long)Karma + delta;

			Karma = (int)Math.Max(StartingConfig.MinimumKarma, Math.Min(StartingConfig.MaximumKarma, next));

			return Karma;
		}

		public long AddXp(long reward)
		{
			if (reward < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(reward), reward, "reward must not be negative");
			}

			Xp = reward > long.MaxValue - Xp ? long.MaxValue : Xp + reward;

			return Xp;
		}

		public bool CanApplyEnergy(int delta)
		{
			return (long)Energy + delta >= 0;
		}

		public bool TryApplyEnergy(int delta)
		{
			if (!CanApplyEnergy(delta))
			{
				return false;
			}

			Energy = (int)Math.Min(StartingConfig.MaximumNeed, (long)Energy + delta);

			return true;
		}

		public void AddSatiety(int delta)
		{
			long next = (long)Satiety + delta;

			Satiety = (int)Math.Max(0, Math.Min(StartingConfig.MaximumNeed, next));

			if (Satiety == 0 || Satiety == StartingConfig.MaximumNeed)
			{
				SatietyRemainder = 0;
			}
		}

		public CharacterSnapshot Capture()
		{
			return new CharacterSnapshot(Wallet.Balance, Xp, Karma, Satiety, SatietyRemainder, Energy);
		}

		public void Restore(CharacterSnapshot snapshot)
		{
			Wallet.Restore(snapshot.Money);
			Xp = snapshot.Xp;
			Karma = snapshot.Karma;
			Satiety = snapshot.Satiety;
			SatietyRemainder = snapshot.SatietyRemainder;
			Energy = snapshot.Energy;
		}

		public static CharacterState StartNew(StartingConfig config)
		{
			if (config == null)
			{
				throw new ArgumentNullException(nameof(config));
			}

			return new CharacterState(config.MoneyMinor, config.Xp, config.Karma, config.Satiety, config.Energy);
		}
	}
}
