using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicCatalogTests
	{
		private const string ActionsHeader = "id,nameKey,durationMinutes,costMinor,rewardXp,energyDelta,satietyDelta,handlerId\n";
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
			string a = actions ?? ActionsHeader + "classic.action.study,k,60,0,12,-5,0,always\n";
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

			Assert.AreEqual(5, catalog.Actions.Count);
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
			ClassicCatalogLoader loader = Loader(actions: ActionsHeader + "Bad Id,k,60,0,12,-5,0,always\n");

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
		public void Get_UnknownId_Throws()
		{
			ClassicCatalog catalog = Loader().Load();

			Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Food.Get(ContentId.Create("classic.food.9")));
			Assert.IsFalse(catalog.Food.TryGet(ContentId.Create("classic.food.9"), out FoodDefinition _));
		}
	}
}
