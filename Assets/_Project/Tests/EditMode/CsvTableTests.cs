using LifeSim.Editor.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class CsvTableTests
	{
		[Test]
		public void ParsePreservesBomQuotedFieldsAndPhysicalLineNumbers()
		{
			string text = "\uFEFFid,name,description\r\nitem,\"Coffee, black\",\"line one\r\nline two\"\r\n";
			CsvTable table = CsvTable.Parse("Items.csv", text);

			Assert.AreEqual(0, table.Issues.Count);
			Assert.AreEqual(3, table.Header.Count);
			Assert.AreEqual(1, table.Rows.Count);
			Assert.AreEqual(2, table.Rows[0].Line);
			Assert.AreEqual("Coffee, black", table.Rows[0].Get("name"));
			Assert.AreEqual("line one\r\nline two", table.Rows[0].Get("description"));
			Assert.IsTrue(table.HasColumn("description"));
		}

		[Test]
		public void ParseReportsMalformedRecordsWithoutReturningPartialRows()
		{
			CsvTable table = CsvTable.Parse("Items.csv", "id,value\nfirst,1\nbroken,\"unclosed");

			Assert.AreEqual(1, table.Issues.Count);
			Assert.AreEqual(3, table.Issues[0].Line);
			Assert.IsTrue(table.Issues[0].Message.Contains("Unterminated quoted field"));
			Assert.AreEqual(0, table.Rows.Count);
			Assert.AreEqual(0, table.Header.Count);
			Assert.IsFalse(table.HasColumn("id"));
		}

		[Test]
		public void ParseReportsRectangularSchemaErrors()
		{
			CsvTable table = CsvTable.Parse("Items.csv", "id,value\nfirst,1\nsecond");

			Assert.AreEqual(1, table.Issues.Count);
			Assert.AreEqual(3, table.Issues[0].Line);
			Assert.IsTrue(table.Issues[0].Message.Contains("Expected 2 fields, found 1"));
			Assert.AreEqual(0, table.Rows.Count);
		}

		[Test]
		public void GetReturnsEmptyForMissingOptionalColumn()
		{
			CsvTable table = CsvTable.Parse("Items.csv", "id,optional\nfirst,\n");

			Assert.AreEqual(0, table.Issues.Count);
			Assert.AreEqual(string.Empty, table.Rows[0].Get("missing"));
			Assert.IsFalse(table.HasColumn("missing"));
		}
	}
}