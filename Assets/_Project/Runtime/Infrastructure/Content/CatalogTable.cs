using System;
using System.Collections.Generic;
using RD.Csv;

namespace CareerXP.Infrastructure.Content
{
	public sealed class CatalogTable
	{
		private readonly CsvDocument _document;

		private CatalogTable(string name, CsvDocument document)
		{
			Name = name;
			_document = document;
		}

		public string Name { get; }

		public int RowCount
		{
			get { return _document.RowCount; }
		}

		public IReadOnlyList<CatalogRow> Rows
		{
			get { return CreateRows(); }
		}

		public static CatalogTable Parse(string name, string text, params string[] requiredColumns)
		{
			if (string.IsNullOrEmpty(name))
			{
				throw new ArgumentException("Table name is required", nameof(name));
			}

			if (text == null)
			{
				throw new CatalogImportException(name, 0, "text is missing");
			}

			CsvDocument document;

			try
			{
				document = CsvReader.Parse(text);
			}
			catch (CsvException exception)
			{
				throw new CatalogImportException(name, exception.Line, exception.Message, exception);
			}

			for (int i = 0; i < requiredColumns.Length; i++)
			{
				if (!document.TryGetColumnIndex(requiredColumns[i], out int _))
				{
					throw new CatalogImportException(name, 1, "missing column '" + requiredColumns[i] + "'");
				}
			}

			return new CatalogTable(name, document);
		}

		private IReadOnlyList<CatalogRow> CreateRows()
		{
			List<CatalogRow> rows = new List<CatalogRow>(_document.RowCount);

			for (int i = 0; i < _document.RowCount; i++)
			{
				rows.Add(new CatalogRow(Name, _document[i]));
			}

			return rows;
		}
	}
}
