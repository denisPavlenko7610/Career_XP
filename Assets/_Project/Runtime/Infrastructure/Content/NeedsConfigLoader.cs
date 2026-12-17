using System;

namespace CareerXP.Infrastructure.Content
{
	public static class NeedsConfigLoader
	{
		public const string SatietyLossRow = "satietyLossPerHour";

		public static NeedsConfig Load(Func<string, string> readText)
		{
			if (readText == null)
			{
				throw new ArgumentNullException(nameof(readText));
			}

			string path = StartingConfigLoader.BalancePath;
			CatalogTable table = CatalogTable.Parse(path, readText(path), "id", "value");

			foreach (CatalogRow row in table.Rows)
			{
				if (row.GetString("id") != SatietyLossRow)
				{
					continue;
				}

				try
				{
					return new NeedsConfig(row.GetInt("value"));
				}
				catch (ArgumentOutOfRangeException exception)
				{
					throw new CatalogImportException(path, row.Line, SatietyLossRow + ": " + exception.Message, exception);
				}
			}

			throw new CatalogImportException(path, 0, "missing balance row '" + SatietyLossRow + "'");
		}
	}
}
