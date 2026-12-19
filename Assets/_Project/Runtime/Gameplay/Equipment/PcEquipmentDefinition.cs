using System;

namespace CareerXP
{
	public sealed class PcEquipmentDefinition : IContentDefinition
	{
		public PcEquipmentDefinition(
			ContentId id,
			string nameKey,
			PcEquipmentSlot slot,
			int tier,
			long priceMinor,
			decimal ratingPoints)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (!Enum.IsDefined(typeof(PcEquipmentSlot), slot))
			{
				throw DefinitionGuard.Fail(id, "slot", "must be a defined PC equipment slot");
			}

			Slot = slot;
			Tier = DefinitionGuard.Positive(id, "tier", tier);
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);

			if (ratingPoints <= 0m)
			{
				throw DefinitionGuard.Fail(id, "ratingPoints", "must be positive");
			}

			RatingPoints = ratingPoints;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public PcEquipmentSlot Slot { get; }

		public int Tier { get; }

		public long PriceMinor { get; }

		public decimal RatingPoints { get; }
	}
}