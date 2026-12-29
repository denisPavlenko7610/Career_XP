using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GoodsTests
	{
		private static readonly ContentId MugId = ContentId.Create("classic.goods.mug");
		private static readonly ContentId VrId = ContentId.Create("classic.goods.vr");

		private static string ReadGameData(string path)
		{
			string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData");

			return File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);
		}

		private static ClassicCatalog LoadCatalog()
		{
			return new ClassicCatalogLoader(ReadGameData).Load();
		}

		private static GameState CreateState(long moneyMinor)
		{
			StartingConfig starting = new StartingConfig(moneyMinor, 0, 0, 80, 85, 480, StartingConfig.MaximumPcRating);

			return GameState.StartNew(starting, new NeedsConfig(3), new GameCalendar(30), 73);
		}

		[Test]
		public void Handle_ExactMoney_BuysTheThingAndRaisesTheRestBonus()
		{
			ClassicCatalog catalog = LoadCatalog();
			GoodsDefinition mug = catalog.Goods.Get(MugId);
			GameState state = CreateState(mug.PriceMinor);
			GoodsPurchaseCommandHandler handler = new GoodsPurchaseCommandHandler(state, catalog.Goods);

			CommandResult result = handler.Handle(new GoodsPurchaseCommand(MugId, Guid.NewGuid()));

			Assert.IsTrue(result.Succeeded);
			Assert.AreEqual(0, state.Character.MoneyMinor);
			Assert.IsTrue(state.Goods.Owns(MugId));
			Assert.AreEqual(mug.Comfort * GoodsState.BasisPointsPerComfortPoint, state.Goods.RestBonusBps);
		}

		[Test]
		public void Handle_OneCentShort_ChangesNothing()
		{
			ClassicCatalog catalog = LoadCatalog();
			long money = catalog.Goods.Get(MugId).PriceMinor - 1;
			GameState state = CreateState(money);
			GoodsPurchaseCommandHandler handler = new GoodsPurchaseCommandHandler(state, catalog.Goods);

			CommandResult result = handler.Handle(new GoodsPurchaseCommand(MugId, Guid.NewGuid()));

			Assert.IsFalse(result.Succeeded);
			Assert.AreEqual(money, state.Character.MoneyMinor);
			Assert.AreEqual(0, state.Goods.OwnedCount);
		}

		[Test]
		public void Handle_SecondPurchaseAndUnknownThing_AreRefused()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(100000);
			GoodsPurchaseCommandHandler handler = new GoodsPurchaseCommandHandler(state, catalog.Goods);
			handler.Handle(new GoodsPurchaseCommand(MugId, Guid.NewGuid()));
			long money = state.Character.MoneyMinor;

			CommandResult repeated = handler.Handle(new GoodsPurchaseCommand(MugId, Guid.NewGuid()));
			CommandResult unknown = handler.Handle(new GoodsPurchaseCommand(ContentId.Create("classic.goods.nothing"), Guid.NewGuid()));

			Assert.AreEqual(CommandStatus.GoodsAlreadyOwned, repeated.Status);
			Assert.AreEqual(CommandStatus.UnknownGoods, unknown.Status);
			Assert.AreEqual(money, state.Character.MoneyMinor);
		}

		[Test]
		public void RestBonus_AllThings_StopsAtTheCapAndShortensRest()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState(long.MaxValue / 4);

			foreach (GoodsDefinition goods in catalog.Goods.All)
			{
				Assert.AreEqual(GoodsPurchaseResult.Purchased, state.Goods.Purchase(goods, state.Character.Wallet, out long _), goods.Id.Value);
			}

			RestDefinition sleep = catalog.Rest.Get(ContentId.Create("classic.rest.2"));

			Assert.AreEqual(GoodsState.MaximumRestBonusBps, state.Goods.RestBonusBps);
			Assert.Less(sleep.GetEffectiveDurationMinutes(0, state.Goods.RestBonusBps), sleep.GetEffectiveDurationMinutes(0));
			Assert.Throws<ArgumentOutOfRangeException>(() => sleep.GetEffectiveDurationMinutes(0, GoodsState.MaximumRestBonusBps + 1));
		}

		[Test]
		public void Restore_KnownIds_KeepsOwnershipAndUnknownIdIsRefused()
		{
			ClassicCatalog catalog = LoadCatalog();
			GoodsState goods = new GoodsState();

			goods.Restore(new GoodsSnapshot(new[] { MugId, VrId }), catalog.Goods);

			Assert.AreEqual(2, goods.OwnedCount);
			CollectionAssert.AreEqual(new[] { MugId, VrId }, goods.Capture().OwnedGoodsIds);
			Assert.Throws<ArgumentException>(() => goods.Restore(new GoodsSnapshot(new[] { ContentId.Create("classic.goods.nothing") }), catalog.Goods));
			Assert.AreEqual(2, goods.OwnedCount);
		}

		[Test]
		public void Catalog_EveryThing_HasAPictureStyle()
		{
			string styles = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "_Project", "UI", "Screens", "RoomItems.uss"));
			HashSet<GoodsCategory> categories = new HashSet<GoodsCategory>();

			foreach (GoodsDefinition goods in LoadCatalog().Goods.All)
			{
				string suffix = goods.Id.Value.Substring(goods.Id.Value.LastIndexOf('.') + 1);
				StringAssert.Contains(".room-item--good-" + suffix + " {", styles);
				categories.Add(goods.Category);
			}

			Assert.AreEqual(Enum.GetValues(typeof(GoodsCategory)).Length, categories.Count);
		}
	}
}
