using System;

namespace CareerXP.Infrastructure.Content
{
	public sealed class CatalogImportException : Exception
	{
		public CatalogImportException(string table, int line, string message, Exception inner = null)
			: base(Format(table, line, message), inner)
		{
			Table = table;
			Line = line;
			Detail = message;
		}

		public string Table { get; }

		public int Line { get; }

		public string Detail { get; }

		private static string Format(string table, int line, string message)
		{
			if (line > 0)
			{
				return table + " line " + line + ": " + message;
			}

			return table + ": " + message;
		}
	}
}
