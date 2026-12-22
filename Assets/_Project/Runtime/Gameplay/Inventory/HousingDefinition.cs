using System;

namespace CareerXP
{
	public enum HousingOwnershipType
	{
		Free,
		Rental,
		Purchase
	}

	public sealed class HousingDefinition : IContentDefinition
	{
		public HousingDefinition(
			ContentId id,
			string nameKey,
			HousingOwnershipType ownershipType,
			long purchaseMinor,
			long rentMinorMonthly,
			int comfort,
			int resaleBps = 0,
			long maintenanceMinorMonthly = 0)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (!Enum.IsDefined(typeof(HousingOwnershipType), ownershipType))
			{
				throw DefinitionGuard.Fail(id, "ownershipType", "is not supported");
			}

			OwnershipType = ownershipType;
			PurchaseMinor = DefinitionGuard.NotNegative(id, "purchaseMinor", purchaseMinor);
			RentMinorMonthly = DefinitionGuard.NotNegative(id, "rentMinorMonthly", rentMinorMonthly);
			Comfort = DefinitionGuard.NotNegative(id, "comfort", comfort);
			ResaleBps = DefinitionGuard.NotNegative(id, "resaleBps", resaleBps);
			MaintenanceMinorMonthly = DefinitionGuard.NotNegative(id, "maintenanceMinorMonthly", maintenanceMinorMonthly);

			if (ResaleBps >= 10000)
			{
				throw DefinitionGuard.Fail(id, "resaleBps", "must be less than 10000");
			}

			if (Comfort > 100)
			{
				throw DefinitionGuard.Fail(id, "comfort", "must not exceed 100");
			}

			switch (ownershipType)
			{
				case HousingOwnershipType.Free:
					if (PurchaseMinor != 0 || RentMinorMonthly != 0 || ResaleBps != 0 || MaintenanceMinorMonthly != 0)
					{
						throw DefinitionGuard.Fail(id, "ownershipType", "free housing must have zero purchase, rent, resale and maintenance values");
					}

					break;
				case HousingOwnershipType.Rental:
					if (PurchaseMinor != 0 || ResaleBps != 0 || MaintenanceMinorMonthly != 0)
					{
						throw DefinitionGuard.Fail(id, "purchaseMinor", "purchase, resale and maintenance values must be zero for rental housing");
					}

					if (RentMinorMonthly == 0)
					{
						throw DefinitionGuard.Fail(id, "rentMinorMonthly", "must be positive for rental housing");
					}

					break;
				case HousingOwnershipType.Purchase:
					if (RentMinorMonthly != 0)
					{
						throw DefinitionGuard.Fail(id, "rentMinorMonthly", "must be zero for purchased housing");
					}

					if (PurchaseMinor == 0)
					{
						throw DefinitionGuard.Fail(id, "purchaseMinor", "must be positive for purchased housing");
					}

					if (ResaleBps == 0)
					{
						throw DefinitionGuard.Fail(id, "resaleBps", "must be positive for purchased housing");
					}

					if (MaintenanceMinorMonthly == 0)
					{
						throw DefinitionGuard.Fail(id, "maintenanceMinorMonthly", "must be positive for purchased housing");
					}

					break;
			}
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public HousingOwnershipType OwnershipType { get; }

		public long PurchaseMinor { get; }

		public long RentMinorMonthly { get; }

		public int Comfort { get; }

		public int ResaleBps { get; }

		public long MaintenanceMinorMonthly { get; }

		public long GetResaleValueMinor()
		{
			long wholeThousands = PurchaseMinor / 10000L;
			long remainder = PurchaseMinor % 10000L;

			return wholeThousands * ResaleBps + remainder * ResaleBps / 10000L;
		}
	}
}