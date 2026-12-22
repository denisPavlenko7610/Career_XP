using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CareerXP
{
	public sealed class HousingSnapshot
	{
		public const string BasicHousingIdValue = "classic.housing.01";
		private readonly ReadOnlyCollection<ContentId> _ownedHousingIds;

		public HousingSnapshot(
			ContentId activeHousingId,
			long monthlyRentMinor,
			long nextRentPaymentMinute,
			IEnumerable<ContentId> ownedHousingIds = null)
		{
			if (!activeHousingId.IsValid)
			{
				throw new ArgumentException("The active housing id is invalid", nameof(activeHousingId));
			}

			if (monthlyRentMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(monthlyRentMinor), monthlyRentMinor, "monthlyRentMinor must not be negative");
			}

			if (nextRentPaymentMinute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(nextRentPaymentMinute), nextRentPaymentMinute, "nextRentPaymentMinute must not be negative");
			}

			if (monthlyRentMinor == 0 && nextRentPaymentMinute != 0)
			{
				throw new ArgumentException("A housing without rent cannot have a next payment date", nameof(nextRentPaymentMinute));
			}

			if (monthlyRentMinor > 0 && (nextRentPaymentMinute == 0 || activeHousingId.Value == BasicHousingIdValue))
			{
				throw new ArgumentException("A rental must have a payment date and cannot be the basic housing", nameof(nextRentPaymentMinute));
			}

			List<ContentId> owned = new List<ContentId>();
			HashSet<ContentId> ownedSet = new HashSet<ContentId>();

			if (ownedHousingIds != null)
			{
				foreach (ContentId housingId in ownedHousingIds)
				{
					if (!housingId.IsValid || !ownedSet.Add(housingId))
					{
						throw new ArgumentException("Owned housing ids must be unique valid ids", nameof(ownedHousingIds));
					}

					owned.Add(housingId);
				}
			}

			ActiveHousingId = activeHousingId;
			MonthlyRentMinor = monthlyRentMinor;
			NextRentPaymentMinute = nextRentPaymentMinute;
			_ownedHousingIds = owned.AsReadOnly();
		}

		public ContentId ActiveHousingId { get; }

		public long MonthlyRentMinor { get; }

		public long NextRentPaymentMinute { get; }

		public IReadOnlyList<ContentId> OwnedHousingIds
		{
			get { return _ownedHousingIds; }
		}

		public bool HasRental
		{
			get { return MonthlyRentMinor > 0; }
		}

		public bool Owns(ContentId housingId)
		{
			return _ownedHousingIds.Contains(housingId);
		}

		public static HousingSnapshot Starting
		{
			get { return new HousingSnapshot(ContentId.Create(BasicHousingIdValue), 0, 0); }
		}
	}
}