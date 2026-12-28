using System;
using System.Collections.Generic;

namespace CareerXP.Presentation
{
	public static class RoomSectionMap
	{
		public const int LowSatiety = 35;
		public const int LowEnergy = 30;

		private static readonly RoomOptionKind[] HomeKinds = Array.Empty<RoomOptionKind>();
		private static readonly RoomOptionKind[] WorkKinds = { RoomOptionKind.Work };
		private static readonly RoomOptionKind[] StudyKinds = { RoomOptionKind.Course };
		private static readonly RoomOptionKind[] PcKinds = { RoomOptionKind.Part, RoomOptionKind.Software };
		private static readonly RoomOptionKind[] LifeKinds = { RoomOptionKind.Food, RoomOptionKind.Rest };

		private static readonly RoomOptionKind[] CityKinds =
		{
			RoomOptionKind.Deposit,
			RoomOptionKind.Housing,
			RoomOptionKind.Business,
			RoomOptionKind.Transport
		};

		public static IReadOnlyList<RoomOptionKind> GetKinds(RoomSection section)
		{
			switch (section)
			{
				case RoomSection.Work:
					return WorkKinds;
				case RoomSection.Study:
					return StudyKinds;
				case RoomSection.Pc:
					return PcKinds;
				case RoomSection.Life:
					return LifeKinds;
				case RoomSection.City:
					return CityKinds;
				default:
					return HomeKinds;
			}
		}

		public static RoomOptionKind GetListKind(RoomOptionKind kind)
		{
			switch (kind)
			{
				case RoomOptionKind.Gig:
					return RoomOptionKind.Work;
				case RoomOptionKind.CourseBuy:
				case RoomOptionKind.Tournament:
					return RoomOptionKind.Course;
				case RoomOptionKind.Withdraw:
					return RoomOptionKind.Deposit;
				case RoomOptionKind.HousingSale:
					return RoomOptionKind.Housing;
				case RoomOptionKind.TransportSale:
					return RoomOptionKind.Transport;
				case RoomOptionKind.BusinessUpgrade:
					return RoomOptionKind.Business;
				default:
					return kind;
			}
		}

		public static RoomSection GetSection(RoomOptionKind kind)
		{
			switch (GetListKind(kind))
			{
				case RoomOptionKind.Work:
					return RoomSection.Work;
				case RoomOptionKind.Course:
					return RoomSection.Study;
				case RoomOptionKind.Part:
				case RoomOptionKind.Software:
					return RoomSection.Pc;
				case RoomOptionKind.Food:
				case RoomOptionKind.Rest:
					return RoomSection.Life;
				default:
					return RoomSection.City;
			}
		}

		public static IReadOnlyList<RoomOption> GetOptions(GameSessionProjection projection, RoomOptionKind kind)
		{
			switch (GetListKind(kind))
			{
				case RoomOptionKind.Food:
					return RoomOptionBuilder.GetFood(projection);
				case RoomOptionKind.Rest:
					return RoomOptionBuilder.GetRest(projection);
				case RoomOptionKind.Course:
					return RoomOptionBuilder.GetStudy(projection);
				case RoomOptionKind.Part:
					return RoomOptionBuilder.GetParts(projection);
				case RoomOptionKind.Software:
					return RoomOptionBuilder.GetSoftware(projection);
				case RoomOptionKind.Deposit:
					return RoomOptionBuilder.GetBank(projection);
				case RoomOptionKind.Housing:
					return RoomOptionBuilder.GetHousing(projection);
				case RoomOptionKind.Transport:
					return RoomOptionBuilder.GetTransport(projection);
				case RoomOptionKind.Business:
					return RoomOptionBuilder.GetBusinesses(projection);
				default:
					return RoomOptionBuilder.GetWork(projection);
			}
		}

		public static bool NeedsAttention(GameSessionProjection projection, RoomSection section)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			switch (section)
			{
				case RoomSection.Study:
					return HasAvailable(RoomOptionBuilder.GetStudy(projection));
				case RoomSection.Pc:
					return HasAvailable(RoomOptionBuilder.GetParts(projection));
				case RoomSection.Life:
					return projection.Snapshot.Satiety < LowSatiety || projection.Snapshot.Energy < LowEnergy;
				case RoomSection.City:
					return HasAvailable(RoomOptionBuilder.GetBusinesses(projection));
				default:
					return false;
			}
		}

		public static bool TryGetSolution(string reasonKey, out RoomSection section, out RoomOptionKind kind)
		{
			kind = RoomOptionKind.Work;
			section = RoomSection.Home;

			switch (reasonKey)
			{
				case "room.need.rank":
				case "room.need.xp":
					return true;
				case "room.need.money":
					break;
				case "room.need.energy":
					kind = RoomOptionKind.Rest;

					break;
				case "room.need.food":
					kind = RoomOptionKind.Food;

					break;
				case "room.need.pc":
					kind = RoomOptionKind.Part;

					break;
				case "room.need.software":
					kind = RoomOptionKind.Software;

					break;
				case "room.need.course":
					kind = RoomOptionKind.Course;

					break;
				default:
					return false;
			}

			section = GetSection(kind);

			return true;
		}

		private static bool HasAvailable(IReadOnlyList<RoomOption> options)
		{
			foreach (RoomOption option in options)
			{
				if (option.IsAvailable)
				{
					return true;
				}
			}

			return false;
		}
	}
}
