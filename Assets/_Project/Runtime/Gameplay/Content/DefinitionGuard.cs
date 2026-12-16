using System;

namespace CareerXP
{
	internal static class DefinitionGuard
	{
		public static ContentId Id(ContentId id)
		{
			if (!id.IsValid)
			{
				throw new ArgumentException("Definition id is missing or invalid", "id");
			}

			return id;
		}

		public static string Text(ContentId id, string field, string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				throw Fail(id, field, "must not be empty");
			}

			return value;
		}

		public static int NotNegative(ContentId id, string field, int value)
		{
			if (value < 0)
			{
				throw Fail(id, field, "must not be negative, was " + value);
			}

			return value;
		}

		public static long NotNegative(ContentId id, string field, long value)
		{
			if (value < 0)
			{
				throw Fail(id, field, "must not be negative, was " + value);
			}

			return value;
		}

		public static int Positive(ContentId id, string field, int value)
		{
			if (value <= 0)
			{
				throw Fail(id, field, "must be positive, was " + value);
			}

			return value;
		}

		public static ArgumentException Fail(ContentId id, string field, string message)
		{
			return new ArgumentException(id.Value + "." + field + " " + message, field);
		}
	}
}
