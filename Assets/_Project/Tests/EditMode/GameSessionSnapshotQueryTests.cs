using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class GameSessionSnapshotQueryTests
	{
		private static GameState CreateState(int karma)
		{
			return GameState.StartNew(
				new StartingConfig(15000, 25, karma, 0, 100, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				1);
		}

		[Test]
		public void Constructor_NullSession_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new GameSessionSnapshotQueryService(null));

			Assert.AreEqual("session", exception.ParamName);
		}

		[Test]
		public void TryGetSnapshot_WhenSessionHasNoState_ReturnsFalse()
		{
			using (GameSession session = new GameSession())
			{
				GameSessionSnapshotQueryService query = new GameSessionSnapshotQueryService(session);

				bool hasSnapshot = query.TryGetSnapshot(out GameSnapshot snapshot);

				Assert.IsFalse(hasSnapshot);
				Assert.AreEqual(default(GameSnapshot), snapshot);
			}
		}

		[Test]
		public void TryGetSnapshot_WhenSessionHasState_ReturnsConsistentValues()
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(0), 17, 1));
				GameSessionSnapshotQueryService query = new GameSessionSnapshotQueryService(session);

				bool hasSnapshot = query.TryGetSnapshot(out GameSnapshot snapshot);

				Assert.IsTrue(hasSnapshot);
				Assert.AreEqual(session.SessionId, snapshot.SessionId);
				Assert.AreNotEqual(Guid.Empty, snapshot.SessionId);
				Assert.AreEqual(0, snapshot.Revision);
				Assert.AreEqual(480, snapshot.TotalMinutes);
				Assert.AreEqual(15000, snapshot.MoneyMinor);
				Assert.AreEqual(25, snapshot.Xp);
				Assert.AreEqual(0, snapshot.Karma);
				Assert.AreEqual(KarmaStatus.Citizen, snapshot.KarmaStatus);
				Assert.AreEqual(0, snapshot.Satiety);
				Assert.AreEqual(100, snapshot.Energy);
			}
		}

		[TestCase(-100, KarmaStatus.Lawbreaker)]
		[TestCase(-31, KarmaStatus.Lawbreaker)]
		[TestCase(-30, KarmaStatus.Unreliable)]
		[TestCase(-1, KarmaStatus.Unreliable)]
		[TestCase(0, KarmaStatus.Citizen)]
		[TestCase(29, KarmaStatus.Citizen)]
		[TestCase(30, KarmaStatus.Reliable)]
		[TestCase(69, KarmaStatus.Reliable)]
		[TestCase(70, KarmaStatus.Exemplary)]
		[TestCase(100, KarmaStatus.Exemplary)]
		public void TryGetSnapshot_KarmaBoundary_ReturnsDefinedStatus(int karma, KarmaStatus expected)
		{
			using (GameSession session = new GameSession())
			{
				session.ReplaceState(new GameSessionState(CreateState(karma), 17, 1));
				GameSessionSnapshotQueryService query = new GameSessionSnapshotQueryService(session);

				bool hasSnapshot = query.TryGetSnapshot(out GameSnapshot snapshot);

				Assert.IsTrue(hasSnapshot);
				Assert.AreEqual(expected, snapshot.KarmaStatus);
			}
		}
	}
}