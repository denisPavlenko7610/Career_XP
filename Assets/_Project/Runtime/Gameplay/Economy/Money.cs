using System;

namespace CareerXP
{
	public readonly struct Money : IEquatable<Money>, IComparable<Money>
	{
		public const int BasisPointsPerUnit = 10000;

		private readonly long _cents;

		private Money(long cents)
		{
			_cents = cents;
		}

		public static Money Zero
		{
			get { return default; }
		}

		public long Cents
		{
			get { return _cents; }
		}

		public bool IsZero
		{
			get { return _cents == 0; }
		}

		public static Money FromCents(long cents)
		{
			if (cents < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(cents), cents, "money must not be negative");
			}

			return new Money(cents);
		}

		public static bool TryFromCents(long cents, out Money money)
		{
			if (cents < 0)
			{
				money = default;

				return false;
			}

			money = new Money(cents);

			return true;
		}

		public static bool TryParsePositiveCents(string value, out Money money)
		{
			money = default;

			if (string.IsNullOrEmpty(value))
			{
				return false;
			}

			long cents = 0;

			for (int i = 0; i < value.Length; i++)
			{
				char character = value[i];

				if (character < '0' || character > '9')
				{
					return false;
				}

				int digit = character - '0';

				if (cents > (long.MaxValue - digit) / 10)
				{
					return false;
				}

				cents = cents * 10 + digit;
			}

			if (cents == 0)
			{
				return false;
			}

			money = new Money(cents);

			return true;
		}

		public Money Add(Money other)
		{
			if (!TryAdd(other, out Money result))
			{
				throw new OverflowException("money would exceed the maximum amount");
			}

			return result;
		}

		public bool TryAdd(Money other, out Money result)
		{
			if (other._cents > long.MaxValue - _cents)
			{
				result = default;

				return false;
			}

			result = new Money(_cents + other._cents);

			return true;
		}

		public Money Subtract(Money other)
		{
			if (!TrySubtract(other, out Money result))
			{
				throw new InvalidOperationException("not enough money: " + _cents + " cents, need " + other._cents);
			}

			return result;
		}

		public bool TrySubtract(Money other, out Money result)
		{
			if (other._cents > _cents)
			{
				result = default;

				return false;
			}

			result = new Money(_cents - other._cents);

			return true;
		}

		public Money ScaleByBasisPoints(int basisPoints)
		{
			if (basisPoints < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(basisPoints), basisPoints, "basisPoints must not be negative");
			}

			decimal scaled = Math.Round((decimal)_cents * basisPoints / BasisPointsPerUnit, 0, MidpointRounding.AwayFromZero);

			if (scaled > long.MaxValue)
			{
				throw new OverflowException("scaled money would exceed the maximum amount");
			}

			return new Money((long)scaled);
		}

		public bool Equals(Money other)
		{
			return _cents == other._cents;
		}

		public override bool Equals(object obj)
		{
			return obj is Money other && Equals(other);
		}

		public override int GetHashCode()
		{
			return _cents.GetHashCode();
		}

		public int CompareTo(Money other)
		{
			return _cents.CompareTo(other._cents);
		}

		public override string ToString()
		{
			return _cents + " cents";
		}

		public static bool operator ==(Money left, Money right)
		{
			return left.Equals(right);
		}

		public static bool operator !=(Money left, Money right)
		{
			return !left.Equals(right);
		}

		public static bool operator <(Money left, Money right)
		{
			return left._cents < right._cents;
		}

		public static bool operator >(Money left, Money right)
		{
			return left._cents > right._cents;
		}

		public static bool operator <=(Money left, Money right)
		{
			return left._cents <= right._cents;
		}

		public static bool operator >=(Money left, Money right)
		{
			return left._cents >= right._cents;
		}
	}
}
