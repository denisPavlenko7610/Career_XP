using System;

namespace CareerXP.Infrastructure.Content
{
	public static class GameCalendarLoader
	{
		public const string MonthDaysRow = "monthDays";

		public static GameCalendar Load(Func<string, string> readText)
		{
			if (readText == null)
			{
				throw new ArgumentNullException(nameof(readText));
			}

			string path = StartingConfigLoader.BalancePath;
			CatalogTable table = CatalogTable.Parse(path, readText(path), "id", "value");

			foreach (CatalogRow row in table.Rows)
			{
				if (row.GetString("id") != MonthDaysRow)
				{
					continue;
				}

				try
				{
					return new GameCalendar(row.GetInt("value"));
				}
				catch (ArgumentOutOfRangeException exception)
				{
					throw new CatalogImportException(path, row.Line, MonthDaysRow + ": " + exception.Message, exception);
				}
			}

			throw new CatalogImportException(path, 0, "missing balance row '" + MonthDaysRow + "'");
		}
	}
}
