using System;

namespace CareerXP
{
	public static class NextPriceQuery
	{
		public static long Find(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			long balanceMinor = projection.Snapshot.MoneyMinor;
			long nextMinor = long.MaxValue;

			foreach (ActionQueryResult action in projection.Actions)
			{
				Include(action.CostMinor, balanceMinor, ref nextMinor);
			}

			if (projection.PcEquipment != null)
			{
				foreach (PcEquipmentSlotProjection slot in projection.PcEquipment.Slots)
				{
					foreach (PcEquipmentItemProjection item in slot.Items)
					{
						Include(item.NetCostMinor, balanceMinor, ref nextMinor);
						Include(item.PriceMinor, balanceMinor, ref nextMinor);
					}
				}
			}

			if (projection.Software != null)
			{
				foreach (SoftwareLicenseProjection license in projection.Software.Licenses)
				{
					Include(license.PriceMinor, balanceMinor, ref nextMinor);
				}
			}

			if (projection.Learning != null)
			{
				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					Include(course.CostMinor, balanceMinor, ref nextMinor);
				}
			}

			if (projection.FoodRest != null)
			{
				foreach (FoodRestOptionProjection food in projection.FoodRest.Food)
				{
					Include(food.CostMinor, balanceMinor, ref nextMinor);
				}

				foreach (FoodRestOptionProjection rest in projection.FoodRest.Rest)
				{
					Include(rest.CostMinor, balanceMinor, ref nextMinor);
				}
			}

			if (projection.Property != null)
			{
				foreach (HousingOptionProjection housing in projection.Property.Housing)
				{
					Include(housing.Definition.PurchaseMinor, balanceMinor, ref nextMinor);
					Include(housing.Definition.RentMinorMonthly, balanceMinor, ref nextMinor);
				}

				foreach (TransportOptionProjection transport in projection.Property.Transport)
				{
					Include(transport.Definition.PriceMinor, balanceMinor, ref nextMinor);
				}
			}

			if (projection.Business != null)
			{
				foreach (BusinessOptionProjection business in projection.Business.Businesses)
				{
					Include(
						business.IsOwnedByPlayer ? business.NextUpgradeCostMinor : business.Definition.SetupCostMinor,
						balanceMinor,
						ref nextMinor);
				}
			}

			return nextMinor;
		}

		private static void Include(long priceMinor, long balanceMinor, ref long nextMinor)
		{
			if (priceMinor > balanceMinor && priceMinor < nextMinor)
			{
				nextMinor = priceMinor;
			}
		}
	}
}