using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RoomLookBuilderTests
	{
		private const long Seed = 20261226;

		private ClassicCatalog _catalog;
		private GameSession _session;
		private GameSessionProjectionQueryService _query;

		private sealed class GameDataTextSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			}
		}

		[SetUp]
		public async Task SetUp()
		{
			GameDataTextSource source = new GameDataTextSource();
			ClassicCatalogProvider catalogProvider = new ClassicCatalogProvider(source);
			ClassicGameSessionFactory sessionFactory = new ClassicGameSessionFactory(source, catalogProvider);
			GameSessionState sessionState = await sessionFactory.CreateNewAsync(Seed);
			_catalog = catalogProvider.Catalog;
			_session = new GameSession();
			_session.ReplaceState(sessionState);
			_query = new GameSessionProjectionQueryService(_session, _catalog);
		}

		[TearDown]
		public void TearDown()
		{
			_session.Dispose();
		}

		[Test]
		public void Build_NullProjection_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => RoomLookBuilder.Build(null));
		}

		[Test]
		public void Build_NewGame_IsThePlainRoom()
		{
			Assert.AreEqual(new RoomLook(0, 0, false, false, false, RoomFinish.Plain), Build());
		}

		[TestCase(1, 0)]
		[TestCase(2, 1)]
		[TestCase(3, 1)]
		[TestCase(4, 2)]
		[TestCase(5, 2)]
		public void Build_MonitorTier_SetsTheDesk(int tier, int deskLevel)
		{
			ContentId monitorId = ContentId.Create("classic.pc.monitor." + tier);
			PcEquipmentState equipment = _session.State.Equipment;

			if (!equipment.IsOwned(monitorId))
			{
				Assert.IsTrue(equipment.TryAddOwnedItem(_catalog.Equipment.Get(monitorId)));
			}

			equipment.Equip(PcEquipmentSlot.Monitor, monitorId);

			Assert.AreEqual(deskLevel, Build().DeskLevel);
		}

		[TestCase(0, 0)]
		[TestCase(1, 1)]
		[TestCase(4, 1)]
		[TestCase(5, 2)]
		[TestCase(10, 2)]
		public void Build_CompletedCourses_SetTheDiplomas(int completedCourses, int diplomas)
		{
			IReadOnlyList<CourseDefinition> courses = new List<CourseDefinition>(_catalog.Courses.All);

			for (int index = 0; index < completedCourses; index++)
			{
				_session.State.Career.RecordCourseCompletion(courses[index].Id);
			}

			Assert.AreEqual(diplomas, Build().Diplomas);
		}

		[Test]
		public void Build_TournamentWin_AddsTheTrophy()
		{
			_session.State.Career.RecordTournamentWin();

			Assert.IsTrue(Build().HasTrophy);
		}

		[TestCase(3, false, false)]
		[TestCase(4, true, false)]
		[TestCase(6, true, false)]
		[TestCase(7, false, true)]
		[TestCase(10, false, true)]
		public void Build_CareerRank_SetsThePosterAndTheSign(int rank, bool hasPoster, bool hasNeonSign)
		{
			List<CareerRankDefinition> ranks = new List<CareerRankDefinition>(_catalog.Ranks.All);
			ranks.Sort((left, right) => left.Rank.CompareTo(right.Rank));

			for (int index = 1; index < rank; index++)
			{
				Assert.IsTrue(_session.State.Career.TryPromote(ranks[index - 1], ranks[index]));
			}

			RoomLook look = Build();

			Assert.AreEqual(hasPoster, look.HasPoster);
			Assert.AreEqual(hasNeonSign, look.HasNeonSign);
		}

		[TestCase("classic.housing.01", RoomFinish.Plain)]
		[TestCase("classic.housing.02", RoomFinish.Plain)]
		[TestCase("classic.housing.03", RoomFinish.Warm)]
		[TestCase("classic.housing.05", RoomFinish.Warm)]
		[TestCase("classic.housing.06", RoomFinish.Light)]
		public void Build_Housing_SetsTheFinish(string housingId, RoomFinish finish)
		{
			ContentId id = ContentId.Create(housingId);
			HousingDefinition definition = _catalog.Housing.Get(id);

			if (definition.OwnershipType == HousingOwnershipType.Purchase)
			{
				Assert.IsTrue(_session.State.Housing.Purchase(id));
			}

			long nextPayment = definition.RentMinorMonthly > 0 ? _session.State.Clock.TotalMinutes + 43200 : 0;
			_session.State.Housing.SetAddress(id, definition.RentMinorMonthly, nextPayment);

			Assert.AreEqual(finish, Build().Finish);
		}

		private RoomLook Build()
		{
			Assert.IsTrue(_query.TryGetProjection(out GameSessionProjection projection));

			return RoomLookBuilder.Build(projection);
		}
	}
}
