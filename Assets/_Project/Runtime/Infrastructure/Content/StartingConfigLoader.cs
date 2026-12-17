using System;
using System.Collections.Generic;

namespace CareerXP.Infrastructure.Content
{
	public static class StartingConfigLoader
	{
		public const string BalancePath = "Balance/Classic.csv";

		public static StartingConfig Load(Func<string, string> readText)
		{
			if (readText == null)
			{
				throw new ArgumentNullException(nameof(readText));
			}

			CatalogTable table = CatalogTable.Parse(BalancePath, readText(BalancePath), "id", "value");
			Dictionary<string, CatalogRow> rows = new Dictionary<string, CatalogRow>();

			foreach (CatalogRow row in table.Rows)
			{
				rows[row.GetString("id")] = row;
			}

			try
			{
				return new StartingConfig(
					ReadLong(rows, "startMoneyMinor"),
					ReadLong(rows, "startXp"),
					ReadInt(rows, "startKarma"),
					ReadInt(rows, "startSatiety"),
					ReadInt(rows, "startEnergy"),
					ReadInt(rows, "startMinute"),
					ReadInt(rows, "startPcRating"));
			}
			catch (ArgumentOutOfRangeException exception)
			{
				CatalogRow row = rows[exception.ParamName];

				throw new CatalogImportException(BalancePath, row.Line, exception.ParamName + ": " + exception.Message, exception);
			}
		}

		private static CatalogRow Find(Dictionary<string, CatalogRow> rows, string id)
		{
			if (!rows.TryGetValue(id, out CatalogRow row))
			{
				throw new CatalogImportException(BalancePath, 0, "missing balance row '" + id + "'");
			}

			return row;
		}

		private static int ReadInt(Dictionary<string, CatalogRow> rows, string id)
		{
			return Find(rows, id).GetInt("value");
		}

		private static long ReadLong(Dictionary<string, CatalogRow> rows, string id)
		{
			return Find(rows, id).GetLong("value");
		}
	}
}
