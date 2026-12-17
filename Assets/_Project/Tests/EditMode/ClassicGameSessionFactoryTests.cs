using System.Collections.Generic;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicGameSessionFactoryTests
	{
		private sealed class FakeTextSource : ICatalogTextSource
		{
			private readonly Dictionary<string, string> _texts = new Dictionary<string, string>
			{
				{ StartingConfigLoader.BalancePath, "id,value\nstartMoneyMinor,15000\nstartXp,0\nstartKarma,0\nstartSatiety,80\nstartEnergy,85\nstartMinute,480\nstartPcRating,10\nsatietyLossPerHour,3\nmonthDays,30\n" },
				{ ContentVersionLoader.Path, "contentVersion\n3\n" }
			};

			public Task<string> ReadTextAsync(string path)
			{
				return Task.FromResult(_texts[path]);
			}
		}

		[Test]
		public async Task CreateNewAsync_UsesConfiguredBalanceAndContentVersion()
		{
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(new FakeTextSource());

			GameSessionState session = await factory.CreateNewAsync(1234);

			Assert.AreEqual(1234, session.GameSeed);
			Assert.AreEqual(3, session.ContentVersion);
			Assert.AreEqual(15000, session.State.Character.MoneyMinor);
			Assert.AreEqual(0, session.State.Character.Xp);
			Assert.AreEqual(0, session.State.Character.Karma);
			Assert.AreEqual(80, session.State.Character.Satiety);
			Assert.AreEqual(85, session.State.Character.Energy);
			Assert.AreEqual(480, session.State.Clock.TotalMinutes);
		}

		[Test]
		public async Task RestoreAsync_RestoresSnapshotWithoutAdvancingClock()
		{
			long minutesBeforeMonthBoundary = new GameCalendar(30).MinutesPerMonth - 1;
			CharacterSnapshot character = new CharacterSnapshot(Money.FromCents(34567), 123, 8, 63, 41, 52);
			GameSessionSaveData data = new GameSessionSaveData(2, 71, character, minutesBeforeMonthBoundary, 8080UL);
			ClassicGameSessionFactory factory = new ClassicGameSessionFactory(new FakeTextSource());

			GameSessionState restored = await factory.RestoreAsync(data);

			Assert.AreEqual(minutesBeforeMonthBoundary, restored.State.Clock.TotalMinutes);
			Assert.AreEqual(34567, restored.State.Character.MoneyMinor);
			Assert.AreEqual(123, restored.State.Character.Xp);
			Assert.AreEqual(8080UL, restored.State.Random.State);
			Assert.AreEqual(71, restored.GameSeed);
		}

		[TestCase("contentVersion\n0\n")]
		[TestCase("contentVersion\n1\n2\n")]
		public void ContentVersionLoader_InvalidVersion_ThrowsCatalogImportException(string text)
		{
			Assert.Throws<CatalogImportException>(() => ContentVersionLoader.Load(text));
		}
	}
}