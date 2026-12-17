using System;

namespace CareerXP.Infrastructure.Content
{
	public static class ContentVersionLoader
	{
		public const string Path = "ContentVersion.csv";

		public static int Load(string text)
		{
			CatalogTable table = CatalogTable.Parse(Path, text, "contentVersion");

			if (table.RowCount != 1)
			{
				throw new CatalogImportException(Path, 0, "expected exactly one content version row");
			}

			int version = table.Rows[0].GetInt("contentVersion");

			if (version <= 0)
			{
				throw new CatalogImportException(Path, table.Rows[0].Line, "contentVersion must be positive");
			}

			return version;
		}
	}
}