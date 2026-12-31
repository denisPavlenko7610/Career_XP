using System;
using System.Collections.Generic;

namespace CareerXP.Presentation
{
	public static class RoomOptionBuilder
	{
		private const string WorkActionPrefix = "classic.action.work_";
		private const string WorkActionKeyPrefix = "room.act.";
		private const string FoodAidActionId = "classic.action.food_aid";
		private const string HumorActionId = "classic.action.humor";
		private const string KarmaActionId = "classic.action.report_project_risk";
		private const int VisibleLockedGigs = 2;
		private const long SmallDepositMinor = 10_000;
		private const long LargeDepositMinor = 100_000;

		private static readonly Dictionary<string, string> GigPictures = new Dictionary<string, string>
		{
			{ "classic.gig.01", "gig-doc" },
			{ "classic.gig.02", "gig-tool" },
			{ "classic.gig.03", "gig-tool" },
			{ "classic.gig.04", "gig-tool" },
			{ "classic.gig.05", "gig-tool" },
			{ "classic.gig.06", "gig-doc" },
			{ "classic.gig.09", "gig-web" },
			{ "classic.gig.10", "gig-web" },
			{ "classic.gig.11", "gig-test" },
			{ "classic.gig.12", "gig-server" },
			{ "classic.gig.14", "gig-server" },
			{ "classic.gig.15", "gig-server" },
			{ "classic.gig.17", "gig-server" },
			{ "classic.gig.18", "gig-test" },
			{ "classic.gig.19", "gig-server" },
			{ "classic.gig.20", "gig-game" },
			{ "classic.gig.21", "gig-doc" },
			{ "classic.gig.22", "gig-doc" },
			{ "classic.gig.23", "gig-teach" },
			{ "classic.gig.24", "gig-doc" },
			{ "classic.gig.25", "gig-server" },
			{ "classic.gig.26", "gig-tool" },
			{ "classic.gig.27", "gig-draw" },
			{ "classic.gig.29", "gig-doc" },
			{ "classic.gig.30", "gig-server" }
		};

		public static IReadOnlyList<RoomOption> GetBank(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			long wallet = projection.Bank.WalletBalance.Cents;
			long deposit = projection.Bank.DepositBalance.Cents;

			return new List<RoomOption>
			{
				CreateTransfer("classic.bank.put_small", RoomOptionKind.Deposit, "room.bank.put", SmallDepositMinor, wallet >= SmallDepositMinor),
				CreateTransfer("classic.bank.put_large", RoomOptionKind.Deposit, "room.bank.put", LargeDepositMinor, wallet >= LargeDepositMinor),
				CreateTransfer("classic.bank.put_all", RoomOptionKind.Deposit, "room.bank.put_all", wallet, wallet > 0),
				CreateTransfer("classic.bank.take_all", RoomOptionKind.Withdraw, "room.bank.take_all", deposit, deposit > 0)
			};
		}

		public static IReadOnlyList<RoomOption> GetHousing(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.Property == null)
			{
				return options;
			}

			foreach (HousingOptionProjection option in projection.Property.Housing)
			{
				HousingDefinition definition = option.Definition;
				bool isPurchase = definition.OwnershipType == HousingOwnershipType.Purchase && !option.IsOwned;
				bool isAvailable = !option.IsActive && (isPurchase ? option.CanPurchase : option.CanActivate);
				string actionKey = isPurchase ? null : "finance.property.action.move_in";
				options.Add(new RoomOption(
					definition.Id,
					RoomOptionKind.Housing,
					option.NameKey,
					"housing-" + GetSuffix(definition.Id),
					0,
					isPurchase ? -definition.PurchaseMinor : 0L,
					0,
					0,
					0,
					isAvailable,
					RequirementFailure.NotEnoughMoney,
					reasonKey: option.IsActive ? "finance.property.here" : null,
					monthlyMinor: -option.MonthlyCostMinor,
					effectBps: option.EffectBps,
					actionKey: actionKey,
					isOwned: option.IsActive));

				if (option.CanSell)
				{
					options.Add(new RoomOption(
						definition.Id,
						RoomOptionKind.HousingSale,
						option.NameKey,
						"housing-" + GetSuffix(definition.Id),
						0,
						definition.GetResaleValueMinor(),
						0,
						0,
						0,
						true,
						RequirementFailure.None));
				}
			}

			return options;
		}

		public static IReadOnlyList<RoomOption> GetTransport(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.Property == null)
			{
				return options;
			}

			foreach (TransportOptionProjection option in projection.Property.Transport)
			{
				TransportDefinition definition = option.Definition;

				if (option.CanSell)
				{
					options.Add(new RoomOption(
						definition.Id,
						RoomOptionKind.TransportSale,
						option.NameKey,
						"transport-" + GetSuffix(definition.Id),
						0,
						definition.GetResaleValueMinor(),
						0,
						0,
						0,
						true,
						RequirementFailure.None,
						monthlyMinor: -definition.MaintenanceMinorMonthly,
						effectBps: definition.TravelTimeReductionBps,
						isOwned: true));

					continue;
				}

				bool hasOther = !option.IsActive && projection.Property.CurrentTransportEffectBps > 0;
				options.Add(new RoomOption(
					definition.Id,
					RoomOptionKind.Transport,
					option.NameKey,
					"transport-" + GetSuffix(definition.Id),
					0,
					-definition.PriceMinor,
					0,
					0,
					0,
					!option.IsActive && !hasOther && option.CanPurchase,
					RequirementFailure.NotEnoughMoney,
					reasonKey: option.IsActive
						? "finance.property.status.active"
						: hasOther ? "finance.property.action.sell_transport_first" : null,
					monthlyMinor: -definition.MaintenanceMinorMonthly,
					effectBps: definition.TravelTimeReductionBps));
			}

			return options;
		}

		public static IReadOnlyList<RoomOption> GetBusinesses(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.Business == null)
			{
				return options;
			}

			foreach (BusinessOptionProjection option in projection.Business.Businesses)
			{
				BusinessDefinition definition = option.Definition;
				bool isOwned = option.IsOwnedByPlayer;
				bool isMaximum = isOwned && option.CurrentLevel >= definition.MaxLevel;
				string reasonKey = isMaximum
					? "finance.business.action.maximum_level"
					: !isOwned && option.IsUnavailable ? "finance.business.action.unavailable" : null;
				options.Add(new RoomOption(
					definition.Id,
					isOwned ? RoomOptionKind.BusinessUpgrade : RoomOptionKind.Business,
					option.NameKey,
					"business-" + GetSuffix(definition.Id),
					0,
					isOwned ? -option.NextUpgradeCostMinor : -definition.SetupCostMinor,
					0,
					0,
					0,
					!isMaximum && (isOwned ? option.CanUpgrade : option.CanPurchase),
					!isOwned && !option.RankRequirementMet ? RequirementFailure.RankTooLow : RequirementFailure.NotEnoughMoney,
					reasonKey: reasonKey,
					monthlyMinor: option.NetPerMinuteMinor,
					level: isOwned ? option.CurrentLevel : 0,
					maxLevel: definition.MaxLevel,
					isOwned: isOwned));
			}

			return options;
		}

		private static RoomOption CreateTransfer(string id, RoomOptionKind kind, string nameKey, long amountMinor, bool isAvailable)
		{
			bool isDeposit = kind == RoomOptionKind.Deposit;

			return new RoomOption(
				ContentId.Create(id),
				kind,
				nameKey,
				"bank-" + GetBankPicture(id),
				0,
				isDeposit ? -amountMinor : amountMinor,
				0,
				0,
				0,
				isAvailable,
				RequirementFailure.NotEnoughMoney,
				reasonKey: isDeposit ? null : "room.bank.empty");
		}

		private static string GetBankPicture(string id)
		{
			switch (id)
			{
				case "classic.bank.put_small":
					return "small";
				case "classic.bank.put_large":
					return "large";
				case "classic.bank.put_all":
					return "all";
				default:
					return "take";
			}
		}

		public static string GetPicture(string prefix, ContentId id)
		{
			return prefix + "-" + GetSuffix(id);
		}

		private static string GetSuffix(ContentId id)
		{
			return id.Value.Substring(id.Value.LastIndexOf('.') + 1);
		}

		public static RoomOption GetPromotion(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			CareerRankProjection next = projection.CareerWork?.NextRank;

			return next == null || !next.IsAvailable
				? null
				: new RoomOption(
					next.Id,
					RoomOptionKind.Promotion,
					next.NameKey,
					"promotion",
					0,
					0,
					0,
					0,
					0,
					true,
					RequirementFailure.None,
					actionKey: WorkActionKeyPrefix + "promotion");
		}

		public static RoomOption GetBestJob(GameSessionProjection projection)
		{
			foreach (RoomOption option in GetWork(projection))
			{
				if (option.Id.Value != KarmaActionId && option.IsAvailable && projection.Snapshot.Energy + option.EnergyDelta >= 0)
				{
					return option;
				}
			}

			return null;
		}

		public static IReadOnlyList<RoomOption> GetWork(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> available = new List<RoomOption>();
			List<RoomOption> locked = new List<RoomOption>();
			RequirementFailure needFailure = RequirementFailure.None;

			foreach (ActionQueryResult action in projection.Actions)
			{
				if (!action.ActionId.Value.StartsWith(WorkActionPrefix, StringComparison.Ordinal))
				{
					continue;
				}

				(action.IsAvailable ? available : locked).Add(CreateAction(
					action,
					RoomOptionKind.Work,
					"work-" + action.ActionId.Value.Substring(WorkActionPrefix.Length),
					WorkActionKeyPrefix + "work"));

				if (!action.IsAvailable && IsNeedFailure(action.Failure))
				{
					needFailure = action.Failure;
				}
			}

			int lockedGigs = 0;

			if (projection.CareerWork != null)
			{
				foreach (CareerGigProjection gig in projection.CareerWork.Gigs)
				{
					string category = GetGigPicture(gig);
					string picture = GetGigCardPicture(gig);
					bool isAvailable = gig.IsAvailable && needFailure == RequirementFailure.None;

					if (!gig.IsAvailable && ++lockedGigs > VisibleLockedGigs)
					{
						continue;
					}

					(isAvailable ? available : locked).Add(new RoomOption(
						gig.Id,
						RoomOptionKind.Gig,
						gig.NameKey,
						picture,
						gig.DurationMinutes,
						gig.RewardMinor,
						gig.RewardXp,
						-gig.EnergyCost,
						0,
						isAvailable,
						gig.IsAvailable ? needFailure : gig.Failure,
						actionKey: WorkActionKeyPrefix + category,
						requiredRating: gig.MinPcRating,
						demandBps: gig.DemandBps,
						isTemporary: gig.IsVacancy));
				}
			}

			available.Sort(CompareWork);
			available.AddRange(locked);
			RoomOption karmaStep = GetKarmaStep(projection);

			if (karmaStep != null)
			{
				available.Insert(0, karmaStep);
			}

			return available.AsReadOnly();
		}

		public static string GetGigCardPicture(CareerGigProjection gig)
		{
			if (gig == null)
			{
				throw new ArgumentNullException(nameof(gig));
			}

			return gig.IsVacancy ? GetGigPicture(gig) : GetPicture("gig", gig.Id);
		}

		private static string GetGigPicture(CareerGigProjection gig)
		{
			if (!gig.IsVacancy)
			{
				return GigPictures.TryGetValue(gig.Id.Value, out string picture) ? picture : "gig-code";
			}

			switch (gig.Topic)
			{
				case WorldTopic.Hardware:
					return "gig-tool";
				case WorldTopic.Networks:
					return "gig-server";
				case WorldTopic.Games:
					return "gig-game";
				case WorldTopic.Data:
					return "gig-doc";
				case WorldTopic.Security:
					return "gig-test";
				default:
					return "gig-code";
			}
		}

		public static IReadOnlyList<RoomOption> GetFood(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.FoodRest != null)
			{
				foreach (FoodRestOptionProjection food in projection.FoodRest.Food)
				{
					options.Add(CreateFoodRest(food, RoomOptionKind.Food));
				}
			}

			AddAction(options, projection, FoodAidActionId, RoomOptionKind.Food, "food-aid");

			return MoveLockedToEnd(options);
		}

		public static IReadOnlyList<RoomOption> GetRest(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.FoodRest != null)
			{
				foreach (FoodRestOptionProjection rest in projection.FoodRest.Rest)
				{
					options.Add(CreateFoodRest(rest, RoomOptionKind.Rest));
				}
			}

			options.Sort(CompareRest);
			AddAction(options, projection, HumorActionId, RoomOptionKind.Rest, "rest-humor");

			return MoveLockedToEnd(options);
		}

		public static IReadOnlyList<RoomOption> GetStudy(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> inProgress = new List<RoomOption>();
			List<RoomOption> offered = new List<RoomOption>();
			List<RoomOption> completed = new List<RoomOption>();

			if (projection.Learning != null)
			{
				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					string picture = "course-" + GetSuffix(course.Id);

					if (course.IsCompleted)
					{
						completed.Add(CreateCourse(course, RoomOptionKind.Course, picture, false, "room.done"));
					}
					else if (course.IsPurchased)
					{
						bool hasEnergy = projection.Snapshot.Energy >= course.NextBlockEnergyCost;
						inProgress.Add(CreateCourse(
							course,
							RoomOptionKind.Course,
							picture,
							course.CanStudy && hasEnergy,
							hasEnergy ? null : "room.need.energy"));
					}
					else
					{
						offered.Add(CreateCourse(
							course,
							RoomOptionKind.CourseBuy,
							picture,
							course.CanPurchase,
							course.CanPurchase ? null : GetCourseReasonKey(projection, course)));
					}
				}
			}

			inProgress.AddRange(MoveLockedToEnd(offered));
			inProgress.AddRange(completed);

			return inProgress.AsReadOnly();
		}

		public static IReadOnlyList<RoomOption> GetParts(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.PcEquipment == null)
			{
				return options.AsReadOnly();
			}

			foreach (PcEquipmentSlotProjection slot in projection.PcEquipment.Slots)
			{
				PcEquipmentItemProjection next = null;

				foreach (PcEquipmentItemProjection item in slot.Items)
				{
					if (!item.IsOwned
						&& item.ItemRatingPoints > slot.CurrentRatingPoints
						&& (next == null || item.ItemRatingPoints < next.ItemRatingPoints))
					{
						next = item;
					}
				}

				if (next == null)
				{
					if (slot.CurrentItemId.HasValue)
					{
						options.Add(new RoomOption(
							slot.CurrentItemId.Value,
							RoomOptionKind.Part,
							slot.CurrentItemNameKey,
							GetPartPicture(slot.Slot, slot.CurrentItemTier),
							0,
							0,
							0,
							0,
							0,
							false,
							RequirementFailure.None,
							reasonKey: "room.best",
							isOwned: true,
							groupKey: GetSlotKey(slot.Slot),
							tier: slot.CurrentItemTier));
					}

					continue;
				}

				options.Add(CreatePart(next, slot.Slot));
			}

			return MoveLockedToEnd(options);
		}

		public static IReadOnlyList<RoomOption> GetSlotParts(GameSessionProjection projection, string groupKey)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.PcEquipment == null)
			{
				return options.AsReadOnly();
			}

			foreach (PcEquipmentSlotProjection slot in projection.PcEquipment.Slots)
			{
				if (GetSlotKey(slot.Slot) != groupKey)
				{
					continue;
				}

				foreach (PcEquipmentItemProjection item in slot.Items)
				{
					if (item.IsEquipped || item.ItemRatingPoints > slot.CurrentRatingPoints)
					{
						options.Add(CreatePart(item, slot.Slot));
					}
				}
			}

			return MoveLockedToEnd(options);
		}

		public static IReadOnlyList<RoomOption> GetGoods(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> forSale = new List<RoomOption>();
			List<RoomOption> upcoming = new List<RoomOption>();
			List<RoomOption> owned = new List<RoomOption>();

			if (projection.Goods == null)
			{
				return forSale.AsReadOnly();
			}

			foreach (GoodsItemProjection item in projection.Goods.Items)
			{
				GoodsDefinition definition = item.Definition;
				string reasonKey = item.IsOwned
					? "room.goods.owned"
					: !item.IsReleased ? "room.goods.year" : item.CanPurchase ? null : "room.need.money";
				(item.IsOwned ? owned : item.IsReleased ? forSale : upcoming).Add(new RoomOption(
					definition.Id,
					RoomOptionKind.Goods,
					definition.NameKey,
					"good-" + GetSuffix(definition.Id),
					0,
					-definition.PriceMinor,
					0,
					0,
					0,
					item.CanPurchase,
					RequirementFailure.None,
					reasonKey: reasonKey,
					effectBps: item.RestBonusBps,
					isOwned: item.IsOwned,
					groupKey: "room.goods." + definition.Category.ToString().ToLowerInvariant(),
					fromYear: definition.FromYear));
			}

			forSale.Sort(ComparePrice);
			upcoming.Sort(CompareYear);
			forSale.AddRange(upcoming);
			forSale.AddRange(owned);

			return forSale.AsReadOnly();
		}

		public static IReadOnlyList<RoomOption> GetTournaments(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.Tournaments != null)
			{
				foreach (TournamentCardProjection tournament in projection.Tournaments.Tournaments)
				{
					options.Add(CreateTournament(tournament));
				}
			}

			return options.AsReadOnly();
		}

		public static IReadOnlyList<RoomOption> GetSoftware(GameSessionProjection projection)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			List<RoomOption> options = new List<RoomOption>();

			if (projection.Software != null)
			{
				foreach (SoftwareLicenseProjection license in projection.Software.Licenses)
				{
					options.Add(new RoomOption(
						license.Id,
						RoomOptionKind.Software,
						license.NameKey,
						"software-" + GetSuffix(license.Id),
						0,
						-license.PriceMinor,
						0,
						0,
						0,
						!license.IsOwned && license.CanPurchase,
						RequirementFailure.None,
						reasonKey: license.IsOwned ? "room.installed" : license.CanPurchase ? null : "room.need.money",
						isOwned: license.IsOwned,
						unlockCount: license.RelatedGigs.Count));
				}
			}

			return MoveLockedToEnd(options);
		}

		private static string GetCourseReasonKey(GameSessionProjection projection, LearningCourseProjection course)
		{
			string prerequisiteKey = course.PrerequisiteNameKey;
			LearningCourseProjection prerequisite = prerequisiteKey == null
				? null
				: FindCourse(projection, candidate => candidate.NameKey == prerequisiteKey);

			return prerequisite != null && !prerequisite.IsCompleted ? "room.need.course" : "room.need.money";
		}

		private static RoomOption CreateCourse(
			LearningCourseProjection course,
			RoomOptionKind kind,
			string picture,
			bool isAvailable,
			string reasonKey)
		{
			bool isStudy = kind == RoomOptionKind.Course;

			return new RoomOption(
				course.Id,
				kind,
				course.NameKey,
				picture,
				isStudy ? course.NextBlockMinutes : course.DurationMinutes,
				isStudy ? 0 : -course.CostMinor,
				course.RewardXp,
				isStudy ? -course.NextBlockEnergyCost : 0,
				0,
				isAvailable,
				RequirementFailure.None,
				isStudy && !course.IsCompleted && course.DurationMinutes > 0
					? 1f - (float)course.RemainingMinutes / course.DurationMinutes
					: -1f,
				reasonKey,
				isOwned: course.IsCompleted);
		}

		public static RoomOption GetRecommended(GameSessionProjection projection)
		{
			IReadOnlyList<RoomOption> work = GetWork(projection);
			RoomOption goalStep = GetGoalStep(projection);

			if (goalStep != null)
			{
				return goalStep;
			}

			RoomOption job = GetBestJob(projection);

			if (job != null)
			{
				return job;
			}

			bool isHungry = false;

			foreach (RoomOption option in work)
			{
				isHungry |= option.Failure == RequirementFailure.SatietyTooLow;
			}

			return GetFirstAvailable(isHungry ? GetFood(projection) : GetRest(projection));
		}

		private static RoomOption GetGoalStep(GameSessionProjection projection)
		{
			CareerRankProjection next = projection.CareerWork?.NextRank;

			if (next == null || !next.XpRequirementMet)
			{
				return null;
			}

			if (!next.RequiredCourseCompleted && next.RequiredCourseId.HasValue)
			{
				RoomOption course = GetCourseStep(projection, next.RequiredCourseId.Value);

				if (course != null)
				{
					return course;
				}
			}

			if (!next.PcRatingRequirementMet)
			{
				RoomOption part = GetPartStep(projection);

				if (part != null)
				{
					return part;
				}
			}

			if (!next.KarmaRequirementMet)
			{
				return GetKarmaStep(projection);
			}

			return next.TournamentWinsRequirementMet ? null : GetTournamentStep(projection);
		}

		private static RoomOption GetKarmaStep(GameSessionProjection projection)
		{
			CareerRankProjection next = projection.CareerWork?.NextRank;

			if (next == null || next.KarmaRequirementMet)
			{
				return null;
			}

			List<RoomOption> options = new List<RoomOption>();
			AddAction(options, projection, KarmaActionId, RoomOptionKind.Work, "work-report");

			return options.Count == 0 ? null : options[0];
		}

		private static RoomOption GetTournamentStep(GameSessionProjection projection)
		{
			if (projection.Tournaments == null)
			{
				return null;
			}

			foreach (TournamentCardProjection tournament in projection.Tournaments.Tournaments)
			{
				if (tournament.CanPlayForReward)
				{
					return CreateTournament(tournament);
				}
			}

			return null;
		}

		private static RoomOption GetCourseStep(GameSessionProjection projection, ContentId requiredCourseId)
		{
			LearningCourseProjection target = FindCourse(projection, course => course.Id == requiredCourseId);
			LearningCourseProjection prerequisite = target;

			while (prerequisite != null && !prerequisite.IsCompleted)
			{
				target = prerequisite;
				string nameKey = target.PrerequisiteNameKey;
				prerequisite = nameKey == null ? null : FindCourse(projection, course => course.NameKey == nameKey);
			}

			if (target == null || target.IsCompleted)
			{
				return null;
			}

			foreach (RoomOption option in GetStudy(projection))
			{
				if (option.Id == target.Id && option.IsAvailable)
				{
					return option;
				}
			}

			return null;
		}

		private static LearningCourseProjection FindCourse(GameSessionProjection projection, Predicate<LearningCourseProjection> match)
		{
			if (projection.Learning != null)
			{
				foreach (LearningCourseProjection course in projection.Learning.Courses)
				{
					if (match(course))
					{
						return course;
					}
				}
			}

			return null;
		}

		private static RoomOption GetPartStep(GameSessionProjection projection)
		{
			RoomOption best = null;

			foreach (RoomOption part in GetParts(projection))
			{
				if (part.IsAvailable && (best == null || IsBetterPart(part, best)))
				{
					best = part;
				}
			}

			return best;
		}

		private static bool IsBetterPart(RoomOption left, RoomOption right)
		{
			decimal leftValue = (decimal)(left.RatingAfter - left.RatingBefore) * -right.MoneyDeltaMinor;
			decimal rightValue = (decimal)(right.RatingAfter - right.RatingBefore) * -left.MoneyDeltaMinor;

			return leftValue > rightValue;
		}

		private static RoomOption GetFirstAvailable(IReadOnlyList<RoomOption> options)
		{
			return options.Count > 0 && options[0].IsAvailable ? options[0] : null;
		}

		private static IReadOnlyList<RoomOption> MoveLockedToEnd(List<RoomOption> options)
		{
			List<RoomOption> result = options.FindAll(option => option.IsAvailable);
			result.AddRange(options.FindAll(option => !option.IsAvailable && !option.IsOwned));
			result.AddRange(options.FindAll(option => !option.IsAvailable && option.IsOwned));

			return result.AsReadOnly();
		}

		private static void AddAction(
			List<RoomOption> options,
			GameSessionProjection projection,
			string actionId,
			RoomOptionKind kind,
			string picture)
		{
			foreach (ActionQueryResult action in projection.Actions)
			{
				if (action.ActionId.Value == actionId)
				{
					options.Add(CreateAction(action, kind, picture));

					return;
				}
			}
		}

		private static RoomOption CreateAction(ActionQueryResult action, RoomOptionKind kind, string picture, string actionKey = null)
		{
			return new RoomOption(
				action.ActionId,
				kind,
				action.NameKey,
				picture,
				action.DurationMinutes,
				action.RewardMinor - action.CostMinor,
				action.RewardXp,
				action.EnergyDelta,
				action.SatietyDelta,
				action.IsAvailable,
				action.Failure,
				actionKey: actionKey);
		}

		private static RoomOption CreatePart(PcEquipmentItemProjection item, PcEquipmentSlot slot)
		{
			return new RoomOption(
				item.Id,
				RoomOptionKind.Part,
				item.NameKey,
				GetPartPicture(slot, item.Tier),
				0,
				item.IsEquipped ? 0 : -item.NetCostMinor,
				0,
				0,
				0,
				!item.IsEquipped && item.CanPurchase,
				RequirementFailure.None,
				reasonKey: item.IsEquipped ? "room.installed" : item.CanPurchase ? null : "room.need.money",
				ratingBefore: item.CurrentPcRating,
				ratingAfter: item.IsEquipped ? item.CurrentPcRating : item.ProjectedPcRating,
				isOwned: item.IsEquipped,
				groupKey: GetSlotKey(slot),
				tier: item.Tier);
		}

		private static RoomOption CreateTournament(TournamentCardProjection tournament)
		{
			return new RoomOption(
				tournament.Id,
				RoomOptionKind.Tournament,
				tournament.NameKey,
				"tournament-" + GetSuffix(tournament.Id),
				0,
				tournament.RewardMinor,
				tournament.RewardXp,
				0,
				0,
				tournament.CanPlayForReward,
				RequirementFailure.None,
				reasonKey: GetTournamentReasonKey(tournament.LockReason),
				actionKey: "room.act.compete");
		}

		private static string GetTournamentReasonKey(TournamentLockReason reason)
		{
			switch (reason)
			{
				case TournamentLockReason.None:
					return null;
				case TournamentLockReason.RequiredXp:
					return "room.need.xp";
				case TournamentLockReason.Cooldown:
					return "room.tournament.wait";
				default:
					return "room.done";
			}
		}

		public static string GetPartPicture(PcEquipmentSlot slot, int tier)
		{
			return "part-" + slot.ToString().ToLowerInvariant() + "-" + tier;
		}

		private static string GetSlotKey(PcEquipmentSlot slot)
		{
			return "pc.equipment.slot." + slot.ToString().ToLowerInvariant();
		}

		private static int ComparePrice(RoomOption left, RoomOption right)
		{
			return right.MoneyDeltaMinor.CompareTo(left.MoneyDeltaMinor);
		}

		private static int CompareYear(RoomOption left, RoomOption right)
		{
			return left.FromYear.CompareTo(right.FromYear);
		}

		private static RoomOption CreateFoodRest(FoodRestOptionProjection option, RoomOptionKind kind)
		{
			return new RoomOption(
				option.Id,
				kind,
				option.NameKey,
				(kind == RoomOptionKind.Food ? "food-" : "rest-") + GetSuffix(option.Id),
				option.DurationMinutes,
				-option.CostMinor,
				0,
				kind == RoomOptionKind.Rest ? option.EnergyAfter - option.EnergyBefore : 0,
				kind == RoomOptionKind.Food ? option.SatietyAfter - option.SatietyBefore : 0,
				option.IsAvailable,
				option.Failure);
		}

		private static bool IsNeedFailure(RequirementFailure failure)
		{
			return failure == RequirementFailure.EnergyTooLow || failure == RequirementFailure.SatietyTooLow;
		}

		private static int CompareRest(RoomOption left, RoomOption right)
		{
			int byEnergy = right.EnergyDelta.CompareTo(left.EnergyDelta);

			return byEnergy != 0 ? byEnergy : left.DurationMinutes.CompareTo(right.DurationMinutes);
		}

		private static long GetHourlyRate(RoomOption option)
		{
			const long RoundingMinor = 10;

			return option.DurationMinutes == 0
				? option.MoneyDeltaMinor
				: option.MoneyDeltaMinor * 60 / option.DurationMinutes / RoundingMinor;
		}

		private static int CompareWork(RoomOption left, RoomOption right)
		{
			int byRate = GetHourlyRate(right).CompareTo(GetHourlyRate(left));

			if (byRate != 0)
			{
				return byRate;
			}

			int byXp = ((long)right.Xp * left.DurationMinutes).CompareTo((long)left.Xp * right.DurationMinutes);

			return byXp != 0 ? byXp : right.DurationMinutes.CompareTo(left.DurationMinutes);
		}
	}
}
