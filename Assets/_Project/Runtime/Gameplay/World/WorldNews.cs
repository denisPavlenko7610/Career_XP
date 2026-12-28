using System;

namespace CareerXP
{
	public sealed class WorldNews
	{
		public WorldNews(WorldEventDefinition definition, int day, int year)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			Day = day;
			Year = year;
		}

		public WorldEventDefinition Definition { get; }

		public int Day { get; }

		public int Year { get; }

		public bool IsActive(int day)
		{
			return day >= Day && day < Day + Definition.DurationDays;
		}
	}
}
