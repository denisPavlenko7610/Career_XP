using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CharacterStateTests
	{
		private const string Header = "id,value,unit\n";

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		private static string Balance(string money = "15000", string xp = "0", string karma = "0", string satiety = "80", string energy = "85", string minute = "480")
		{
			return Header
				+ "startMoneyMinor," + money + ",minor\n"
				+ "startXp," + xp + ",xp\n"
				+ "startKarma," + karma + ",point\n"
				+ "startSatiety," + satiety + ",point\n"
				+ "startEnergy," + energy + ",point\n"
				+ "startMinute," + minute + ",minute\n"
				+ "startPcRating,10,point\n";
		}

		private static StartingConfig Load(string text)
		{
			return StartingConfigLoader.Load(path => text);
		}

		[Test]
		public void StartNew_RealBalanceData_MatchesGddStartValues()
		{
			StartingConfig config = StartingConfigLoader.Load(path => File.ReadAllText(Path.Combine(GameDataRoot, path), Encoding.UTF8));

			CharacterState state = CharacterState.StartNew(config);

			Assert.AreEqual(15000, state.MoneyMinor);
			Assert.AreEqual(0, state.Xp);
			Assert.AreEqual(0, state.Karma);
			Assert.AreEqual(80, state.Satiety);
			Assert.AreEqual(85, state.Energy);
			Assert.AreEqual(8 * 60, config.StartMinute);
			Assert.AreEqual(10, config.PcRating);
		}

		[Test]
		public void StartNew_ChangedConfiguration_ChangesState()
		{
			CharacterState state = CharacterState.StartNew(Load(Balance(money: "99900", xp: "5", karma: "-20", satiety: "50", energy: "60", minute: "0")));

			Assert.AreEqual(99900, state.MoneyMinor);
			Assert.AreEqual(5, state.Xp);
			Assert.AreEqual(-20, state.Karma);
			Assert.AreEqual(50, state.Satiety);
			Assert.AreEqual(60, state.Energy);
		}

		[Test]
		public void StartNew_NewGamesAreIndependentObjects()
		{
			StartingConfig config = Load(Balance());

			Assert.AreNotSame(CharacterState.StartNew(config), CharacterState.StartNew(config));
		}

		[Test]
		public void StartNew_NullConfig_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => CharacterState.StartNew(null));
		}

		[Test]
		public void StartingConfig_BoundaryValues_AreAccepted()
		{
			StartingConfig low = new StartingConfig(0, 0, StartingConfig.MinimumKarma, 0, 0, 0);
			StartingConfig high = new StartingConfig(long.MaxValue, long.MaxValue, StartingConfig.MaximumKarma, 100, 100, int.MaxValue);

			Assert.AreEqual(-100, CharacterState.StartNew(low).Karma);
			Assert.AreEqual(100, CharacterState.StartNew(high).Satiety);
			Assert.AreEqual(long.MaxValue, CharacterState.StartNew(high).Xp);
		}

		[TestCase(-1L, 0L, 0, 0, 0, 0, "startMoneyMinor")]
		[TestCase(0L, -1L, 0, 0, 0, 0, "startXp")]
		[TestCase(0L, 0L, -101, 0, 0, 0, "startKarma")]
		[TestCase(0L, 0L, 101, 0, 0, 0, "startKarma")]
		[TestCase(0L, 0L, 0, -1, 0, 0, "startSatiety")]
		[TestCase(0L, 0L, 0, 101, 0, 0, "startSatiety")]
		[TestCase(0L, 0L, 0, 0, -1, 0, "startEnergy")]
		[TestCase(0L, 0L, 0, 0, 101, 0, "startEnergy")]
		[TestCase(0L, 0L, 0, 0, 0, -1, "startMinute")]
		public void StartingConfig_OutOfRange_IsRefusedWithFieldName(long money, long xp, int karma, int satiety, int energy, int minute, string field)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => new StartingConfig(money, xp, karma, satiety, energy, minute));

			Assert.AreEqual(field, exception.ParamName);
		}

		[TestCase(0)]
		[TestCase(120)]
		public void StartingConfig_PcRatingBoundary_IsAccepted(int pcRating)
		{
			StartingConfig config = new StartingConfig(0, 0, 0, 0, 0, 0, pcRating);

			Assert.AreEqual(pcRating, config.PcRating);
		}

		[TestCase(-1)]
		[TestCase(121)]
		public void StartingConfig_PcRatingOutsideBoundary_IsRejected(int pcRating)
		{
			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
				() => new StartingConfig(0, 0, 0, 0, 0, 0, pcRating));

			Assert.AreEqual("startPcRating", exception.ParamName);
		}

		[Test]
		public void Load_OutOfRangeValue_ReportsFileLineAndField()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load(Balance(satiety: "120")));

			Assert.AreEqual(StartingConfigLoader.BalancePath, exception.Table);
			Assert.AreEqual(5, exception.Line);
			StringAssert.Contains("startSatiety", exception.Message);
		}

		[Test]
		public void Load_MissingRow_IsRefused()
		{
			string text = Header + "startMoneyMinor,15000,minor\n";

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load(text));

			StringAssert.Contains("missing balance row 'startXp'", exception.Message);
		}

		[Test]
		public void Load_NonNumericValue_ReportsLine()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load(Balance(energy: "lots")));

			Assert.AreEqual(6, exception.Line);
		}
	}
}
