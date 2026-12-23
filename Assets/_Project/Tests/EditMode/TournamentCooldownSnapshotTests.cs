using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TournamentCooldownSnapshotTests
	{
		[Test]
		public void TournamentCooldownSnapshot_InvalidTournamentId_ThrowsArgumentException()
		{
			Assert.Throws<ArgumentException>(() => new TournamentCooldownSnapshot(default(ContentId), 0));
		}

		[Test]
		public void TournamentCooldownSnapshot_NegativeMinute_ThrowsArgumentOutOfRangeException()
		{
			ContentId tournamentId = ContentId.Create("classic.tournament.1");

			Assert.Throws<ArgumentOutOfRangeException>(() => new TournamentCooldownSnapshot(tournamentId, -1));
		}

		[TestCase(0L)]
		[TestCase(123L)]
		public void TournamentCooldownSnapshot_ValidValues_PreservesTournamentIdAndMinute(long lastWinMinute)
		{
			ContentId tournamentId = ContentId.Create("classic.tournament.1");

			TournamentCooldownSnapshot snapshot = new TournamentCooldownSnapshot(tournamentId, lastWinMinute);

			Assert.AreEqual(tournamentId, snapshot.TournamentId);
			Assert.AreEqual(lastWinMinute, snapshot.LastWinMinute);
		}
	}
}