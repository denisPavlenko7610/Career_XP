using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class ClassicCatalog
	{
		public ClassicCatalog(
			ContentCatalog<ActionDefinition> actions,
			ContentCatalog<FoodDefinition> food,
			ContentCatalog<RestDefinition> rest,
			ContentCatalog<HousingDefinition> housing,
			ContentCatalog<CareerRankDefinition> ranks,
			ContentCatalog<GigDefinition> gigs,
			ContentCatalog<PcEquipmentDefinition> equipment,
			ContentCatalog<PcPresetDefinition> presets,
			ContentCatalog<SoftwareDefinition> software,
			ContentCatalog<EducationDefinition> education,
			ContentCatalog<CourseDefinition> courses,
			ContentCatalog<QuizQuestionDefinition> quizQuestions,
			ContentCatalog<TournamentDefinition> tournaments,
			ContentCatalog<TransportDefinition> transports,
			ContentCatalog<BusinessDefinition> businesses,
			CorporationRequirements corporationRequirements,
			ContentCatalog<GoodsDefinition> goods = null)
		{
			Actions = actions ?? throw new ArgumentNullException(nameof(actions));
			Food = food ?? throw new ArgumentNullException(nameof(food));
			Rest = rest ?? throw new ArgumentNullException(nameof(rest));
			Housing = housing ?? throw new ArgumentNullException(nameof(housing));
			Ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			Gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));
			Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
			Presets = presets ?? throw new ArgumentNullException(nameof(presets));
			Software = software ?? throw new ArgumentNullException(nameof(software));
			Education = education ?? throw new ArgumentNullException(nameof(education));
			Courses = courses ?? throw new ArgumentNullException(nameof(courses));
			QuizQuestions = quizQuestions ?? throw new ArgumentNullException(nameof(quizQuestions));
			Tournaments = tournaments ?? throw new ArgumentNullException(nameof(tournaments));
			Transports = transports ?? throw new ArgumentNullException(nameof(transports));
			Businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
			CorporationRequirements = corporationRequirements ?? throw new ArgumentNullException(nameof(corporationRequirements));
			Goods = goods ?? new ContentCatalog<GoodsDefinition>(Array.Empty<GoodsDefinition>());

			StartingEducation = ValidateEducation(Education);
			ValidateHousing(Housing);
			ValidateTransports(Transports);
			ValidateBusinesses(Businesses, Ranks);
			ValidateEquipment(Equipment);
			ValidatePresets(Presets, Equipment);
			ValidateTournamentQuestions(Tournaments, QuizQuestions);

			foreach (GigDefinition gig in gigs.All)
			{
				if (!ranks.Contains(gig.RequiredRankId))
				{
					throw DefinitionGuard.Fail(gig.Id, "requiredRankId", "refers to unknown rank " + gig.RequiredRankId.Value);
				}

				if (gig.RequiredSoftwareId.HasValue && !software.Contains(gig.RequiredSoftwareId.Value))
				{
					throw DefinitionGuard.Fail(gig.Id, "requiredSoftwareId", "refers to unknown software " + gig.RequiredSoftwareId.Value.Value);
				}
			}

			ValidateSoftwareUnlocks(gigs, software);
		}

		public ContentCatalog<ActionDefinition> Actions { get; }

		public ContentCatalog<FoodDefinition> Food { get; }

		public ContentCatalog<RestDefinition> Rest { get; }

		public ContentCatalog<HousingDefinition> Housing { get; }

		public ContentCatalog<CareerRankDefinition> Ranks { get; }

		public ContentCatalog<GigDefinition> Gigs { get; }

		public ContentCatalog<PcEquipmentDefinition> Equipment { get; }

		public ContentCatalog<PcPresetDefinition> Presets { get; }

		public ContentCatalog<SoftwareDefinition> Software { get; }

		public ContentCatalog<EducationDefinition> Education { get; }

		public ContentCatalog<CourseDefinition> Courses { get; }

		public ContentCatalog<QuizQuestionDefinition> QuizQuestions { get; }

		public ContentCatalog<TournamentDefinition> Tournaments { get; }

		public ContentCatalog<TransportDefinition> Transports { get; }

		public ContentCatalog<BusinessDefinition> Businesses { get; }

		public CorporationRequirements CorporationRequirements { get; }

		public ContentCatalog<GoodsDefinition> Goods { get; }

		public EducationDefinition StartingEducation { get; }

		private static EducationDefinition ValidateEducation(ContentCatalog<EducationDefinition> education)
		{
			const int expectedLevelCount = 4;

			if (education.Count != expectedLevelCount)
			{
				throw new ArgumentException("Education catalog must define exactly " + expectedLevelCount + " levels");
			}

			Dictionary<int, EducationDefinition> levels = new Dictionary<int, EducationDefinition>();
			EducationDefinition startingEducation = null;

			foreach (EducationDefinition definition in education.All)
			{
				if (definition.Level > expectedLevelCount)
				{
					throw DefinitionGuard.Fail(definition.Id, "level", "must not exceed " + expectedLevelCount);
				}

				if (!levels.TryAdd(definition.Level, definition))
				{
					throw DefinitionGuard.Fail(definition.Id, "level", "is duplicated");
				}

				if (definition.IsStarting)
				{
					if (startingEducation != null)
					{
						throw DefinitionGuard.Fail(definition.Id, "isStarting", "must be true for exactly one level");
					}

					startingEducation = definition;
				}
			}

			if (startingEducation == null)
			{
				throw new ArgumentException("Education catalog must define exactly one starting level");
			}

			if (startingEducation.Level != 1 || startingEducation.PrerequisiteId.HasValue)
			{
				throw DefinitionGuard.Fail(startingEducation.Id, "isStarting", "must be level 1 without a prerequisite");
			}

			if (startingEducation.CostMinor != 0 || startingEducation.DurationMinutes != 0)
			{
				throw DefinitionGuard.Fail(startingEducation.Id, "isStarting", "must have zero cost and duration");
			}

			if (!levels.ContainsKey(1) || !levels.ContainsKey(2) || !levels.ContainsKey(3) || !levels.ContainsKey(4))
			{
				throw new ArgumentException("Education levels must be consecutive from 1 to " + expectedLevelCount);
			}

			for (int level = 2; level <= expectedLevelCount; level++)
			{
				EducationDefinition current = levels[level];
				EducationDefinition previous = levels[level - 1];

				if (current.IsStarting)
				{
					throw DefinitionGuard.Fail(current.Id, "isStarting", "only level 1 may be starting");
				}

				if (!current.PrerequisiteId.HasValue || !current.PrerequisiteId.Value.Equals(previous.Id))
				{
					throw DefinitionGuard.Fail(current.Id, "prerequisiteId", "must refer to the immediately preceding education level");
				}

				if (current.DurationMinutes == 0)
				{
					throw DefinitionGuard.Fail(current.Id, "durationMinutes", "must be positive for non-starting levels");
				}
			}

			return startingEducation;
		}

		private static void ValidateHousing(ContentCatalog<HousingDefinition> housing)
		{
			const int expectedHousingCount = 10;

			if (housing.Count != expectedHousingCount)
			{
				throw new ArgumentException("Housing catalog must define exactly " + expectedHousingCount + " offers");
			}

			int freeHousingCount = 0;

			foreach (HousingDefinition definition in housing.All)
			{
				if (definition.OwnershipType == HousingOwnershipType.Free)
				{
					freeHousingCount++;
				}
			}

			if (freeHousingCount != 1)
			{
				throw new ArgumentException("Housing catalog must include exactly one free option");
			}
		}

		private static void ValidateTransports(ContentCatalog<TransportDefinition> transports)
		{
			const int expectedTransportCount = 10;

			if (transports.Count != expectedTransportCount)
			{
				throw new ArgumentException("Transport catalog must define exactly " + expectedTransportCount + " vehicles");
			}
		}

		private static void ValidateBusinesses(
			ContentCatalog<BusinessDefinition> businesses,
			ContentCatalog<CareerRankDefinition> ranks)
		{
			const int expectedBusinessCount = 9;
			const long minimumSetupCostMinor = 100000L;
			const long maximumSetupCostMinor = 50000000L;

			if (businesses.Count != expectedBusinessCount)
			{
				throw new ArgumentException("Business catalog must define exactly " + expectedBusinessCount + " businesses");
			}

			bool includesMinimumSetupCost = false;
			bool includesMaximumSetupCost = false;

			foreach (BusinessDefinition definition in businesses.All)
			{
				if (definition.SetupCostMinor < minimumSetupCostMinor || definition.SetupCostMinor > maximumSetupCostMinor)
				{
					throw DefinitionGuard.Fail(
						definition.Id,
						"setupCostMinor",
						"must be between " + minimumSetupCostMinor + " and " + maximumSetupCostMinor);
				}

				if (!ranks.Contains(definition.RequiredRankId))
				{
					throw DefinitionGuard.Fail(
						definition.Id,
						"requiredRankId",
						"refers to unknown rank " + definition.RequiredRankId.Value);
				}

				includesMinimumSetupCost |= definition.SetupCostMinor == minimumSetupCostMinor;
				includesMaximumSetupCost |= definition.SetupCostMinor == maximumSetupCostMinor;
			}

			if (!includesMinimumSetupCost || !includesMaximumSetupCost)
			{
				throw new ArgumentException("Business catalog must span setup costs from 1000 to 500000 dollars");
			}
		}

		private static void ValidateTournamentQuestions(
			ContentCatalog<TournamentDefinition> tournaments,
			ContentCatalog<QuizQuestionDefinition> quizQuestions)
		{
			foreach (TournamentDefinition tournament in tournaments.All)
			{
				int availableQuestions = 0;

				foreach (QuizQuestionDefinition question in quizQuestions.All)
				{
					if (question.Difficulty == tournament.Difficulty)
					{
						availableQuestions++;
					}
				}

				if (availableQuestions < tournament.QuestionCount)
				{
					throw DefinitionGuard.Fail(tournament.Id, "difficulty", "has fewer quiz questions than questionCount");
				}
			}
		}

		private static void ValidateSoftwareUnlocks(
			ContentCatalog<GigDefinition> gigs,
			ContentCatalog<SoftwareDefinition> software)
		{
			if (software.Count == 0)
			{
				return;
			}

			HashSet<SoftwareCategory> unlockedCategories = new HashSet<SoftwareCategory>();

			foreach (GigDefinition gig in gigs.All)
			{
				if (gig.RequiredSoftwareId.HasValue)
				{
					unlockedCategories.Add(software.Get(gig.RequiredSoftwareId.Value).Category);
				}
			}

			foreach (SoftwareCategory category in Enum.GetValues(typeof(SoftwareCategory)))
			{
				if (!unlockedCategories.Contains(category))
				{
					throw new ArgumentException("Software category " + category + " does not unlock a career action");
				}
			}
		}

		private static void ValidateEquipment(ContentCatalog<PcEquipmentDefinition> equipment)
		{
			PcEquipmentSlot[] slots =
			{
				PcEquipmentSlot.Cpu,
				PcEquipmentSlot.Gpu,
				PcEquipmentSlot.Ram,
				PcEquipmentSlot.Ssd,
				PcEquipmentSlot.Monitor,
				PcEquipmentSlot.Internet
			};

			foreach (PcEquipmentSlot slot in slots)
			{
				Dictionary<int, PcEquipmentDefinition> tiers = new Dictionary<int, PcEquipmentDefinition>();

				foreach (PcEquipmentDefinition item in equipment.All)
				{
					if (item.Slot != slot)
					{
						continue;
					}

					if (!tiers.TryAdd(item.Tier, item))
					{
						throw DefinitionGuard.Fail(item.Id, "tier", "is duplicated for slot " + slot);
					}
				}

				if (tiers.Count < 4 || tiers.Count > 6)
				{
					throw new ArgumentException("PC equipment slot " + slot + " must define 4 to 6 tiers");
				}

				PcEquipmentDefinition previous = null;

				for (int tier = 1; tier <= tiers.Count; tier++)
				{
					if (!tiers.TryGetValue(tier, out PcEquipmentDefinition current))
					{
						throw new ArgumentException("PC equipment slot " + slot + " is missing tier " + tier);
					}

					if (tier == 1 && current.PriceMinor != 0)
					{
						throw DefinitionGuard.Fail(current.Id, "priceMinor", "tier 1 must be free");
					}

					if (previous != null && current.PriceMinor <= previous.PriceMinor)
					{
						throw DefinitionGuard.Fail(current.Id, "priceMinor", "must increase with each equipment tier");
					}

					if (previous != null && current.RatingPoints <= previous.RatingPoints)
					{
						throw DefinitionGuard.Fail(current.Id, "ratingPoints", "must increase with each equipment tier");
					}

					previous = current;
				}
			}
		}

		private static void ValidatePresets(
			ContentCatalog<PcPresetDefinition> presets,
			ContentCatalog<PcEquipmentDefinition> equipment)
		{
			int slotCount = Enum.GetValues(typeof(PcEquipmentSlot)).Length;

			foreach (PcPresetDefinition preset in presets.All)
			{
				if (preset.EquipmentIds.Count != slotCount)
				{
					throw DefinitionGuard.Fail(preset.Id, "equipment", "must include exactly one item for every PC slot");
				}

				HashSet<PcEquipmentSlot> slots = new HashSet<PcEquipmentSlot>();
				long priceMinor = 0;
				decimal ratingPoints = 0m;

				foreach (ContentId equipmentId in preset.EquipmentIds)
				{
					if (!equipment.TryGet(equipmentId, out PcEquipmentDefinition item))
					{
						throw DefinitionGuard.Fail(preset.Id, "equipment", "refers to unknown item " + equipmentId.Value);
					}

					if (item.Tier != preset.Tier)
					{
						throw DefinitionGuard.Fail(preset.Id, "equipment", "item " + equipmentId.Value + " has a different tier");
					}

					if (!slots.Add(item.Slot))
					{
						throw DefinitionGuard.Fail(preset.Id, "equipment", "contains more than one item for slot " + item.Slot);
					}

					if (item.PriceMinor > long.MaxValue - priceMinor || item.RatingPoints > decimal.MaxValue - ratingPoints)
					{
						throw DefinitionGuard.Fail(preset.Id, "equipment", "component totals exceed supported ranges");
					}

					priceMinor += item.PriceMinor;
					ratingPoints += item.RatingPoints;
				}

				if (slots.Count != slotCount)
				{
					throw DefinitionGuard.Fail(preset.Id, "equipment", "must include every PC slot");
				}

				if (priceMinor != preset.ExpectedPriceMinor)
				{
					throw DefinitionGuard.Fail(preset.Id, "expectedPriceMinor", "does not match the component price total");
				}

				if (PcRatingCalculator.Calculate(ratingPoints) != preset.ExpectedRating)
				{
					throw DefinitionGuard.Fail(preset.Id, "expectedRating", "does not match the component rating total");
				}
			}
		}
	}
}
