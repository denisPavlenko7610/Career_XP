using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class CareerProgressionTests
	{
		private static CareerRankDefinition CreateRank(string id, int rank)
		{
			ContentId rankId = ContentId.Create(id);

			return new CareerRankDefinition(rankId, "test.rank.name", rank, 0, 0, 0, null, -100, 0);
		}

		[Test]
		public void RecordCourseCompletion_InvalidCourseId_ThrowsArgumentException()
		{
			CareerProgression progression = new CareerProgression();

			Assert.Throws<ArgumentException>(() => progression.RecordCourseCompletion(default(ContentId)));
		}

		[Test]
		public void RecordTournamentWin_AtMaximumWins_ThrowsInvalidOperationException()
		{
			CareerProgressionSnapshot snapshot = new CareerProgressionSnapshot(
				ContentId.Create("classic.rank.01"),
				new ContentId[0],
				int.MaxValue);
			CareerProgression progression = new CareerProgression(snapshot);

			Assert.Throws<InvalidOperationException>(() => progression.RecordTournamentWin());
		}

		[Test]
		public void RecordTournamentWin_InvalidTournamentId_ThrowsArgumentException()
		{
			CareerProgression progression = new CareerProgression();

			Assert.Throws<ArgumentException>(() => progression.RecordTournamentWin(default(ContentId), 0));
		}

		[Test]
		public void RecordTournamentWin_NegativeMinute_ThrowsArgumentOutOfRangeException()
		{
			CareerProgression progression = new CareerProgression();
			ContentId tournamentId = ContentId.Create("classic.tournament.1");

			Assert.Throws<ArgumentOutOfRangeException>(() => progression.RecordTournamentWin(tournamentId, -1));
		}

		[Test]
		public void RecordTournamentWin_EmptyOperationId_ThrowsArgumentException()
		{
			CareerProgression progression = new CareerProgression();
			ContentId tournamentId = ContentId.Create("classic.tournament.1");

			Assert.Throws<ArgumentException>(() => progression.RecordTournamentWin(tournamentId, 0, Guid.Empty));
		}

		[Test]
		public void RecordTournamentWin_DuplicateOperationId_ThrowsInvalidOperationException()
		{
			CareerProgression progression = new CareerProgression();
			ContentId tournamentId = ContentId.Create("classic.tournament.1");
			Guid operationId = Guid.NewGuid();
			progression.RecordTournamentWin(tournamentId, 0, operationId);

			Assert.Throws<InvalidOperationException>(() => progression.RecordTournamentWin(tournamentId, 1, operationId));
		}

		[Test]
		public void TryPromote_NullCurrentRank_ThrowsArgumentNullException()
		{
			CareerProgression progression = new CareerProgression();
			CareerRankDefinition nextRank = CreateRank("classic.rank.02", 2);

			Assert.Throws<ArgumentNullException>(() => progression.TryPromote(null, nextRank));
		}

		[Test]
		public void TryPromote_NullNextRank_ThrowsArgumentNullException()
		{
			CareerProgression progression = new CareerProgression();
			CareerRankDefinition currentRank = CreateRank("classic.rank.01", 1);

			Assert.Throws<ArgumentNullException>(() => progression.TryPromote(currentRank, null));
		}

		[Test]
		public void TryGetLastTournamentWinMinute_RecordedTournament_ReturnsLastWinMinute()
		{
			CareerProgression progression = new CareerProgression();
			ContentId tournamentId = ContentId.Create("classic.tournament.1");
			progression.RecordTournamentWin(tournamentId, 0);

			bool found = progression.TryGetLastTournamentWinMinute(tournamentId, out long minute);

			Assert.IsTrue(found);
			Assert.AreEqual(0L, minute);
		}

		[Test]
		public void TryGetLastTournamentWinMinute_UnrecordedTournament_ReturnsFalseAndZeroMinute()
		{
			CareerProgression progression = new CareerProgression();
			ContentId recordedTournamentId = ContentId.Create("classic.tournament.1");
			ContentId unrecordedTournamentId = ContentId.Create("classic.tournament.2");
			progression.RecordTournamentWin(recordedTournamentId, 123);

			bool found = progression.TryGetLastTournamentWinMinute(unrecordedTournamentId, out long minute);

			Assert.IsFalse(found);
			Assert.AreEqual(0L, minute);
		}

		[Test]
		public void TryGetLastTournamentWinMinute_InvalidTournamentId_ReturnsFalseAndZeroMinute()
		{
			CareerProgression progression = new CareerProgression();

			bool found = progression.TryGetLastTournamentWinMinute(default(ContentId), out long minute);

			Assert.IsFalse(found);
			Assert.AreEqual(0L, minute);
		}
	}
}