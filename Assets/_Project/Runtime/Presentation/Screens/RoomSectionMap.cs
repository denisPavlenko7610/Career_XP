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
		private static readonly RoomOptionKind[] StudyKinds = { RoomOptionKind.Course, RoomOptionKind.Tournament };
		private static readonly RoomOptionKind[] PcKinds = { RoomOptionKind.Part, RoomOptionKind.Software };
		private static readonly RoomOptionKind[] LifeKinds = { RoomOptionKind.Food, RoomOptionKind.Rest, RoomOptionKind.Goods };

		private static readonly RoomOptionKind[] CityKinds =
		{
			RoomOptionKind.Deposit,
			RoomOptionKind.Housing,
			RoomOptionKind.Business,
			RoomOptionKind.Transport
		};

		private static readonly string[] PartGroups =
		{
			"pc.equipment.slot.cpu",
			"pc.equipment.slot.gpu",
			"pc.equipment.slot.ram",
			"pc.equipment.slot.ssd",
			"pc.equipment.slot.monitor",
			"pc.equipment.slot.internet"
		};

		private static readonly string[] GoodsGroups =
		{
			"room.goods.comfort",
			"room.goods.kitchen",
			"room.goods.hobby",
			"room.goods.tech",
			"room.goods.nature",
			"room.goods.collection"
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
				case RoomOptionKind.Promotion:
					return RoomOptionKind.Work;
				case RoomOptionKind.CourseBuy:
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
				case RoomOptionKind.Tournament:
					return RoomSection.Study;
				case RoomOptionKind.Part:
				case RoomOptionKind.Software:
					return RoomSection.Pc;
				case RoomOptionKind.Food:
				case RoomOptionKind.Rest:
				case RoomOptionKind.Goods:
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
				case RoomOptionKind.Tournament:
					return RoomOptionBuilder.GetTournaments(projection);
				case RoomOptionKind.Goods:
					return RoomOptionBuilder.GetGoods(projection);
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
					return GetWorkRows(projection);
			}
		}

		public static bool IsShop(RoomOptionKind kind)
		{
			RoomOptionKind listKind = GetListKind(kind);

			return listKind != RoomOptionKind.Work && listKind != RoomOptionKind.Deposit;
		}

		public static bool TryGetMoreKey(RoomOptionKind kind, out string key)
		{
			switch (GetListKind(kind))
			{
				case RoomOptionKind.Work:
					key = "room.more.work";

					return true;
				case RoomOptionKind.Course:
					key = "room.more.study";

					return true;
				case RoomOptionKind.Part:
					key = "room.more.part";

					return true;
				case RoomOptionKind.Business:
					key = "room.more.business";

					return true;
				default:
					key = null;

					return false;
			}
		}

		public static string GetGroupPicture(string groupKey)
		{
			switch (groupKey)
			{
				case "room.goods.comfort":
					return "good-sofa";
				case "room.goods.kitchen":
					return "good-mug";
				case "room.goods.hobby":
					return "good-guitar";
				case "room.goods.tech":
					return "good-turntable";
				case "room.goods.nature":
					return "good-ficus";
				case "room.goods.collection":
					return "good-painting";
				default:
					return "part-" + groupKey.Substring(groupKey.LastIndexOf('.') + 1);
			}
		}

		public static IReadOnlyList<string> GetGroupKeys(RoomOptionKind kind)
		{
			switch (GetListKind(kind))
			{
				case RoomOptionKind.Part:
					return PartGroups;
				case RoomOptionKind.Goods:
					return GoodsGroups;
				default:
					return Array.Empty<string>();
			}
		}

		public static IReadOnlyList<RoomOption> GetOptions(GameSessionProjection projection, RoomOptionKind kind, string groupKey)
		{
			if (groupKey == null)
			{
				return GetOptions(projection, kind);
			}

			if (GetListKind(kind) == RoomOptionKind.Part)
			{
				return RoomOptionBuilder.GetSlotParts(projection, groupKey);
			}

			List<RoomOption> filtered = new List<RoomOption>();

			foreach (RoomOption option in GetOptions(projection, kind))
			{
				if (option.GroupKey == groupKey)
				{
					filtered.Add(option);
				}
			}

			return filtered.AsReadOnly();
		}

		public static bool NeedsAttention(GameSessionProjection projection, RoomSection section)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			switch (section)
			{
				case RoomSection.Work:
					return RoomOptionBuilder.GetPromotion(projection) != null;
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
				case "room.need.tournament":
					kind = RoomOptionKind.Tournament;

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

		private static IReadOnlyList<RoomOption> GetWorkRows(GameSessionProjection projection)
		{
			RoomOption promotion = RoomOptionBuilder.GetPromotion(projection);
			IReadOnlyList<RoomOption> work = RoomOptionBuilder.GetWork(projection);

			if (promotion == null)
			{
				return work;
			}

			List<RoomOption> rows = new List<RoomOption>(work.Count + 1) { promotion };
			rows.AddRange(work);

			return rows.AsReadOnly();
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
