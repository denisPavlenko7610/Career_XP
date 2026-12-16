using System;

namespace CareerXP
{
	public readonly struct ContentId : IEquatable<ContentId>, IComparable<ContentId>
	{
		public const int MaxLength = 128;

		private readonly string _value;

		private ContentId(string value)
		{
			_value = value;
		}

		public string Value
		{
			get { return _value ?? string.Empty; }
		}

		public bool IsValid
		{
			get { return IsValidValue(_value); }
		}

		public static ContentId Create(string value)
		{
			if (value == null)
			{
				throw new ArgumentNullException(nameof(value));
			}

			if (!IsValidValue(value))
			{
				throw new ArgumentException("Invalid content id: '" + value + "'", nameof(value));
			}

			return new ContentId(value);
		}

		public static bool TryCreate(string value, out ContentId id)
		{
			if (!IsValidValue(value))
			{
				id = default;

				return false;
			}

			id = new ContentId(value);

			return true;
		}

		public static bool IsValidValue(string value)
		{
			if (string.IsNullOrEmpty(value) || value.Length > MaxLength)
			{
				return false;
			}

			bool segmentStart = true;

			for (int i = 0; i < value.Length; i++)
			{
				char c = value[i];

				if (c == '.')
				{
					if (segmentStart)
					{
						return false;
					}

					segmentStart = true;

					continue;
				}

				bool allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';

				if (!allowed)
				{
					return false;
				}

				segmentStart = false;
			}

			return !segmentStart;
		}

		public bool Equals(ContentId other)
		{
			return string.Equals(Value, other.Value, StringComparison.Ordinal);
		}

		public override bool Equals(object obj)
		{
			return obj is ContentId other && Equals(other);
		}

		public override int GetHashCode()
		{
			return Value.GetHashCode();
		}

		public int CompareTo(ContentId other)
		{
			return string.CompareOrdinal(Value, other.Value);
		}

		public override string ToString()
		{
			return Value;
		}

		public static bool operator ==(ContentId left, ContentId right)
		{
			return left.Equals(right);
		}

		public static bool operator !=(ContentId left, ContentId right)
		{
			return !left.Equals(right);
		}
	}
}
