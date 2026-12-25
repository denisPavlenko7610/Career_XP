using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class BusinessPurchaseCommandHandlerTests
	{
		private static ClassicCatalog LoadCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			ClassicCatalogLoader loader = new ClassicCatalogLoader(
				path => File.ReadAllText(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8));

			return loader.Load();
		}

		private static GameState CreateState()
		{
			return GameState.StartNew(
				new StartingConfig(1000, 0, 0, 80, 85, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				73);
		}

		[Test]
		public void Constructor_NullState_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessPurchaseCommandHandler(null, catalog.Businesses, catalog.Ranks));

			Assert.AreEqual("state", exception.ParamName);
		}

		[Test]
		public void Constructor_NullBusinesses_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessPurchaseCommandHandler(state, null, catalog.Ranks));

			Assert.AreEqual("businesses", exception.ParamName);
		}

		[Test]
		public void Constructor_NullRanks_ThrowsArgumentNullException()
		{
			ClassicCatalog catalog = LoadCatalog();
			GameState state = CreateState();

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new BusinessPurchaseCommandHandler(state, catalog.Businesses, null));

			Assert.AreEqual("ranks", exception.ParamName);
		}
	}
}