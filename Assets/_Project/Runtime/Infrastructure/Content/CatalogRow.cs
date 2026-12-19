using System;
using System.Globalization;
using RD.Csv;

namespace CareerXP.Infrastructure.Content
{
	public sealed class CatalogRow
	{
		private readonly string _table;
		private readonly CsvRow _row;

		internal CatalogRow(string table, CsvRow row)
		{
			_table = table;
			_row = row;
		}

		public int Line
		{
			get { return _row.Line; }
		}

		public string GetString(string column)
		{
			return Read(column, () => _row[column]);
		}

		public string GetOptionalString(string column)
		{
			string value = GetString(column);

			if (value.Length == 0)
			{
				return null;
			}

			return value;
		}

		public int? GetOptionalInt(string column)
		{
			string value = GetString(column);

			if (value.Length == 0)
			{
				return null;
			}

			return GetInt(column);
		}

		public int GetInt(string column)
		{
			return Read(column, () => _row.GetInt32(column));
		}

		public long GetLong(string column)
		{
			return Read(column, () => _row.GetInt64(column));
		}

		public decimal GetDecimal(string column)
		{
			return Read(column, () => decimal.Parse(
				_row[column],
				NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
				CultureInfo.InvariantCulture));
		}

		public bool GetBool(string column)
		{
			return Read(column, () => _row.GetBoolean(column));
		}

		private T Read<T>(string column, Func<T> read)
		{
			try
			{
				return read();
			}
			catch (Exception exception) when (exception is FormatException || exception is OverflowException || exception is System.Collections.Generic.KeyNotFoundException)
			{
				throw new CatalogImportException(_table, _row.Line, "column '" + column + "': " + exception.Message, exception);
			}
		}
	}
}
