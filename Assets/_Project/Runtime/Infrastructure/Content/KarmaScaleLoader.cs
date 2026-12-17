using System;
using System.Collections.Generic;

namespace CareerXP.Infrastructure.Content
{
	public static class KarmaScaleLoader
	{
		public const string KarmaRanksPath = "Catalogs/Classic/KarmaRanks.csv";

		public static KarmaScale Load(Func<string, string> readText)
		{
			if (readText == null)
			{
				throw new ArgumentNullException(nameof(readText));
			}

			CatalogTable table = CatalogTable.Parse(KarmaRanksPath, readText(KarmaRanksPath), "id", "nameKey", "minKarma", "maxKarma");
			List<KarmaRankDefinition> ranks = new List<KarmaRankDefinition>();

			foreach (CatalogRow row in table.Rows)
			{
				try
				{
					ranks.Add(new KarmaRankDefinition(ContentId.Create(row.GetString("id")), row.GetString("nameKey"), row.GetInt("minKarma"), row.GetInt("maxKarma")));
				}
				catch (ArgumentException exception)
				{
					throw new CatalogImportException(KarmaRanksPath, row.Line, exception.Message, exception);
				}
			}

			try
			{
				return new KarmaScale(ranks);
			}
			catch (ArgumentException exception)
			{
				throw new CatalogImportException(KarmaRanksPath, 0, exception.Message, exception);
			}
		}
	}
}
