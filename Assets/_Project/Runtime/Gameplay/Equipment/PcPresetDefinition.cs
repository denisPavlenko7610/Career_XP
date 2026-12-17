using System.Collections.Generic;

namespace CareerXP
{
	public sealed class PcPresetDefinition : IContentDefinition
	{
		public PcPresetDefinition(ContentId id, string nameKey, int tier, long expectedPriceMinor, int expectedRating, IReadOnlyList<ContentId> equipmentIds)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			Tier = DefinitionGuard.Positive(id, "tier", tier);
			ExpectedPriceMinor = DefinitionGuard.NotNegative(id, "expectedPriceMinor", expectedPriceMinor);
			ExpectedRating = DefinitionGuard.NotNegative(id, "expectedRating", expectedRating);

			if (equipmentIds == null || equipmentIds.Count == 0)
			{
				throw DefinitionGuard.Fail(id, "equipment", "must list at least one item");
			}

			List<ContentId> items = new List<ContentId>(equipmentIds.Count);
			HashSet<ContentId> seen = new HashSet<ContentId>();

			foreach (ContentId equipmentId in equipmentIds)
			{
				if (!equipmentId.IsValid)
				{
					throw DefinitionGuard.Fail(id, "equipment", "contains an invalid id");
				}

				if (!seen.Add(equipmentId))
				{
					throw DefinitionGuard.Fail(id, "equipment", "contains duplicate " + equipmentId.Value);
				}

				items.Add(equipmentId);
			}

			EquipmentIds = items.AsReadOnly();
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Tier { get; }

		public long ExpectedPriceMinor { get; }

		public int ExpectedRating { get; }

		public IReadOnlyList<ContentId> EquipmentIds { get; }
	}
}
