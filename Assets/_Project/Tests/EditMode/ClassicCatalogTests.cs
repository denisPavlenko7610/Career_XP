using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicCatalogTests
	{
		private sealed class InvalidDefinition : IContentDefinition
		{
			public ContentId Id
			{
				get { return default; }
			}
		}

		private const string ActionsHeader = "id,nameKey,durationMinutes,costMinor,rewardMinor,minimumEnergy,minimumSatiety,maximumSatiety,rewardXp,energyDelta,satietyDelta,cooldownMinutes,handlerId,targetPcRating\n";
		private const string FoodHeader = "id,nameKey,priceMinor,durationMinutes,satietyGain\n";
		private const string RestHeader = "id,nameKey,priceMinor,durationMinutes,energyGain\n";
		private const string RanksHeader = "id,nameKey,rank,xpRequired,payMinorPerHour,minPcRating,requiredCourseId,minKarma,tournamentWinsRequired\n";
		private const string GigsHeader = "id,nameKey,durationMinutes,rewardMinor,rewardXp,energyCost,requiredRankId,minPcRating,requiredSoftwareId\n";

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		private static ClassicCatalogLoader Loader(string actions = null, string food = null, string rest = null, string ranks = null, string gigs = null)
		{
			string a = actions ?? ActionsHeader + "classic.action.study,k,60,0,0,0,0,,12,-5,0,0,always,\n";
			string f = food ?? FoodHeader + "classic.food.1,k,500,30,35\n";
			string r = rest ?? RestHeader + "classic.rest.1,k,0,120,25\n";
			string k = ranks ?? RanksHeader + "classic.rank.01,k,1,0,800,10,,-100,0\n";
			string g = gigs ?? GigsHeader + "classic.gig.01,k,60,1200,10,8,classic.rank.01,10,\n";

			return new ClassicCatalogLoader(path =>
			{
				switch (path)
				{
					case ClassicCatalogLoader.ActionsPath: return a;
					case ClassicCatalogLoader.FoodPath: return f;
					case ClassicCatalogLoader.RestPath: return r;
					case ClassicCatalogLoader.RanksPath: return k;
					case ClassicCatalogLoader.GigsPath: return g;
				}

				throw new InvalidOperationException(path);
			});
		}

		[Test]
		public void Load_RealGameData_BuildsAllCatalogsWithManifestCounts()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

			ClassicCatalog catalog = loader.Load();

			Assert.AreEqual(21, catalog.Actions.Count);
			Assert.AreEqual(8, catalog.Food.Count);
			Assert.AreEqual(6, catalog.Rest.Count);
			Assert.AreEqual(10, catalog.Ranks.Count);
			Assert.AreEqual(21, catalog.Gigs.Count);
		}

		[Test]
		public void Load_RealGameData_RankPrerequisiteIsOptional()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

			ClassicCatalog catalog = loader.Load();

			Assert.IsFalse(catalog.Ranks.Get(ContentId.Create("classic.rank.01")).RequiredCourseId.HasValue);
			Assert.AreEqual(ContentId.Create("classic.course.basics"), catalog.Ranks.Get(ContentId.Create("classic.rank.02")).RequiredCourseId.Value);
		}

		[Test]
		public void Load_RealGameData_ActionRequirementsAndEffects_AreTyped()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ClassicCatalog catalog = loader.Load();
			ActionDefinition study = catalog.Actions.Get(ContentId.Create("classic.action.study"));
			ActionDefinition simpleOrder = catalog.Actions.Get(ContentId.Create("classic.action.simple_order"));
			ActionDefinition foodAid = catalog.Actions.Get(ContentId.Create("classic.action.food_aid"));
			ActionDefinition work = catalog.Actions.Get(ContentId.Create("classic.action.work_1"));

			Assert.AreEqual(12, study.Effects.RewardXp);
			Assert.AreEqual(-5, study.Effects.EnergyDelta);
			Assert.AreEqual(0, study.CooldownMinutes);
			Assert.AreEqual(1200, simpleOrder.Effects.RewardMinor);
			Assert.AreEqual(10, simpleOrder.Effects.RewardXp);
			Assert.AreEqual(99, foodAid.Requirements.MaximumSatiety.Value);
			Assert.AreEqual(15, work.Requirements.MinimumEnergy);
			Assert.AreEqual(20, work.Requirements.MinimumSatiety);
		}

		[Test]
		public void Load_OfficePcUpgrade_HasExpectedPriceAndTargetRating()
		{
			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));
			ActionDefinition upgrade = loader.Load().Actions.Get(ContentId.Create("classic.action.pc_upgrade_office"));

			Assert.AreEqual(25000, upgrade.CostMinor);
			Assert.AreEqual(5, upgrade.DurationMinutes);
			Assert.AreEqual(25, upgrade.Effects.TargetPcRating.Value);
		}

		[Test]
		public void Load_ActionRequirementBoundaryValues_AreAccepted()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.boundary,k,60,0,0,0,100,100,0,0,0,0,always,\n");

			ActionRequirement requirements = loader.Load().Actions.Get(ContentId.Create("classic.action.boundary")).Requirements;

			Assert.AreEqual(0, requirements.MinimumEnergy);
			Assert.AreEqual(100, requirements.MinimumSatiety);
			Assert.AreEqual(100, requirements.MaximumSatiety.Value);
		}

		[Test]
		public void Load_ActionRequirementAboveBoundary_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.work_1,k,60,0,0,101,20,,0,-8,0,0,rank_work,\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.ActionsPath, exception.Message);
			StringAssert.Contains("classic.action.work_1.minimumEnergy", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_ActionMaximumBelowMinimum_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "classic.action.food_aid,k,60,0,0,0,20,19,0,0,15,0,food_aid_if_needed,\n");

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_GigWithUnknownRank_IsRefusedWithIdAndField()
		{
			ClassicCatalogLoader loader = Loader(gigs: GigsHeader + "classic.gig.01,k,60,1200,10,8,classic.rank.99,10,\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.gig.01", exception.Message);
			StringAssert.Contains("requiredRankId", exception.Message);
		}

		[Test]
		public void Load_NegativePrice_IsRefusedWithPathLineIdAndField()
		{
			ClassicCatalogLoader loader = Loader(food: FoodHeader + "classic.food.1,k,-5,30,35\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains(ClassicCatalogLoader.FoodPath, exception.Message);
			StringAssert.Contains("classic.food.1.priceMinor", exception.Message);
			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Load_ZeroDuration_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(rest: RestHeader + "classic.rest.1,k,0,0,25\n");

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_DuplicateId_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(food: FoodHeader + "classic.food.1,k,500,30,35\nclassic.food.1,k,200,15,18\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			StringAssert.Contains("classic.food.1", exception.Message);
		}

		[Test]
		public void Load_MalformedId_IsRefused()
		{
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "Bad Id,k,60,0,0,0,0,,0,0,0,0,always,\n");

			Assert.Throws<CatalogImportException>(() => loader.Load());
		}

		[Test]
		public void Load_NonNumericField_IsRefusedWithLine()
		{
			ClassicCatalogLoader loader = Loader(ranks: RanksHeader + "classic.rank.01,k,1,abc,800,10,,-100,0\n");

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => loader.Load());

			Assert.AreEqual(2, exception.Line);
		}

		[Test]
		public void Catalog_InvalidDefinitionId_IsRefused()
		{
			Assert.Throws<ArgumentException>(() => new ContentCatalog<InvalidDefinition>(new[] { new InvalidDefinition() }));
		}

		[Test]
		public void Catalog_All_CannotBeModifiedThroughCollectionInterface()
		{
			ContentCatalog<ActionDefinition> catalog = Loader().Load().Actions;
			IList<ActionDefinition> items = catalog.All as IList<ActionDefinition>;

			Assert.IsNotNull(items);
			Assert.Throws<NotSupportedException>(() => items.Clear());
			Assert.AreEqual(3, catalog.Count);
		}

		[Test]
		public void Get_UnknownId_Throws()
		{
			ClassicCatalog catalog = Loader().Load();

			Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Food.Get(ContentId.Create("classic.food.9")));
			Assert.IsFalse(catalog.Food.TryGet(ContentId.Create("classic.food.9"), out FoodDefinition _));
		}
	}
}
