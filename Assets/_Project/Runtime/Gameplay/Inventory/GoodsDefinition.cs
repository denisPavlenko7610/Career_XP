using System;

namespace CareerXP
{
	public sealed class GoodsDefinition : IContentDefinition
	{
		public GoodsDefinition(ContentId id, string nameKey, GoodsCategory category, long priceMinor, int comfort, int fromYear)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (!Enum.IsDefined(typeof(GoodsCategory), category))
			{
				throw DefinitionGuard.Fail(id, "category", "is not supported");
			}

			if (priceMinor <= 0)
			{
				throw DefinitionGuard.Fail(id, "priceMinor", "must be positive");
			}

			Category = category;
			PriceMinor = priceMinor;
			Comfort = DefinitionGuard.Positive(id, "comfort", comfort);
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public GoodsCategory Category { get; }

		public long PriceMinor { get; }

		public int Comfort { get; }

		public int FromYear { get; }
	}
}
