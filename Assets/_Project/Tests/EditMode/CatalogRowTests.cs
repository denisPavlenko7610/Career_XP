using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CatalogRowTests
	{
		[Test]
		public void GetOptionalInt_EmptyField_ReturnsNull()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,value\nrow,\n", "value");

			Assert.IsNull(table.Rows[0].GetOptionalInt("value"));
		}

		[TestCase("0", 0)]
		[TestCase("-2147483648", int.MinValue)]
		[TestCase("2147483647", int.MaxValue)]
		public void GetOptionalInt_ValidInteger_ReturnsValue(string value, int expected)
		{
			CatalogTable table = CatalogTable.Parse("t", "id,value\nrow," + value + "\n", "value");

			Assert.AreEqual(expected, table.Rows[0].GetOptionalInt("value"));
		}

		[Test]
		public void GetOptionalInt_Overflow_ThrowsCatalogImportException()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,value\nrow,2147483648\n", "value");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(
				() => table.Rows[0].GetOptionalInt("value"));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("value", exception.Message);
		}

		[TestCase("true", true)]
		[TestCase("false", false)]
		public void GetBool_ValidValue_ReturnsBoolean(string value, bool expected)
		{
			CatalogTable table = CatalogTable.Parse("t", "id,value\nrow," + value + "\n", "value");

			Assert.AreEqual(expected, table.Rows[0].GetBool("value"));
		}

		[Test]
		public void GetBool_InvalidValue_ThrowsCatalogImportException()
		{
			CatalogTable table = CatalogTable.Parse("t", "id,value\nrow,invalid\n", "value");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(
				() => table.Rows[0].GetBool("value"));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("value", exception.Message);
		}
	}
}