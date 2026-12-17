namespace CareerXP
{
	public sealed class Wallet
	{
		public Wallet(Money opening)
		{
			Balance = opening;
		}

		public Money Balance { get; private set; }

		public void Restore(Money balance)
		{
			Balance = balance;
		}

		public bool CanSpend(Money amount)
		{
			return amount <= Balance;
		}

		public bool TrySpend(Money amount)
		{
			if (!Balance.TrySubtract(amount, out Money next))
			{
				return false;
			}

			Balance = next;

			return true;
		}

		public bool TryDeposit(Money amount)
		{
			if (!Balance.TryAdd(amount, out Money next))
			{
				return false;
			}

			Balance = next;

			return true;
		}
	}
}
