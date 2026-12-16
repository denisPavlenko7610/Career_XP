using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ContentIdTests
	{
		[TestCase("classic.food.1")]
		[TestCase("classic.pc.cpu.1")]
		[TestCase("modern.prof.programmer")]
		[TestCase("stone_age.tool.flint_knife")]
		[TestCase("a")]
		public void IsValidValue_WellFormed_ReturnsTrue(string value)
		{
			Assert.IsTrue(ContentId.IsValidValue(value), value);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(".a")]
		[TestCase("a.")]
		[TestCase("a..b")]
		[TestCase("Classic.food")]
		[TestCase("classic food")]
		[TestCase("classic-food")]
		[TestCase("класс.еда")]
		public void IsValidValue_Malformed_ReturnsFalse(string value)
		{
			Assert.IsFalse(ContentId.IsValidValue(value), value);
		}

		[Test]
		public void IsValidValue_OverMaxLength_ReturnsFalse()
		{
			Assert.IsFalse(ContentId.IsValidValue(new string('a', ContentId.MaxLength + 1)));
			Assert.IsTrue(ContentId.IsValidValue(new string('a', ContentId.MaxLength)));
		}

		[Test]
		public void Create_Invalid_Throws()
		{
			Assert.Throws<ArgumentException>(() => ContentId.Create("Bad Id"));
			Assert.Throws<ArgumentNullException>(() => ContentId.Create(null));
		}

		[Test]
		public void Equals_SameValue_AreEqualAndHashEqual()
		{
			ContentId a = ContentId.Create("classic.food.1");
			ContentId b = ContentId.Create("classic.food.1");

			Assert.AreEqual(a, b);
			Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
			Assert.IsTrue(a == b);
		}

		[Test]
		public void Default_IsNotValid()
		{
			Assert.IsFalse(default(ContentId).IsValid);
		}

		[Test]
		public void SavedValue_RoundTripsWithoutDisplayText()
		{
			ContentId id = ContentId.Create("classic.food.1");

			ContentId restored = ContentId.Create(id.Value);

			Assert.AreEqual(id, restored);
		}

		[Test]
		public void GameData_ClassicCatalogs_AllIdsAreValidAndUnique()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData", "Catalogs", "Classic"));
			List<string> failures = new List<string>();
			HashSet<string> seen = new HashSet<string>();

			foreach (string file in Directory.GetFiles(root, "*.csv"))
			{
				if (Path.GetFileName(file) == "PcPresetItems.csv")
				{
					continue;
				}

				CatalogTable table = CatalogTable.Parse(file, File.ReadAllText(file, Encoding.UTF8), "id");

				foreach (CatalogRow row in table.Rows)
				{
					string id = row.GetString("id");

					if (!ContentId.IsValidValue(id))
					{
						failures.Add(Path.GetFileName(file) + " line " + row.Line + ": invalid id '" + id + "'");
					}
					else if (!seen.Add(id))
					{
						failures.Add(Path.GetFileName(file) + " line " + row.Line + ": duplicate id '" + id + "'");
					}
				}
			}

			CollectionAssert.IsEmpty(failures, string.Join("\n", failures));
		}
	}
}
