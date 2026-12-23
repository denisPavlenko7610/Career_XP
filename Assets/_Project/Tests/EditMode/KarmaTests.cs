using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class KarmaTests
	{
		private const string Header = "id,nameKey,minKarma,maxKarma\n";

		private static KarmaRankDefinition Rank(string id, int minKarma, int maxKarma)
		{
			ContentId rankId = ContentId.Create(id);

			return new KarmaRankDefinition(rankId, "test.karma.name", minKarma, maxKarma);
		}

		private static KarmaScale RealScale()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return KarmaScaleLoader.Load(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
		}

		private static KarmaScale Load(string rows)
		{
			return KarmaScaleLoader.Load(path => Header + rows);
		}

		private static CharacterState NewState(int karma = 0)
		{
			return CharacterState.StartNew(new StartingConfig(0, 0, karma, 80, 85, 480));
		}

		[Test]
		public void KarmaScale_NullRanks_ThrowsArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => new KarmaScale(null));
		}

		[Test]
		public void KarmaScale_EmptyRanks_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(() => new KarmaScale(new KarmaRankDefinition[0]));

			StringAssert.Contains("The karma scale needs at least one status", exception.Message);
		}

		[Test]
		public void KarmaScale_NotEndingAtMaximumKarma_ThrowsArgumentException()
		{
			KarmaRankDefinition[] ranks = { Rank("test.karma.1", -100, 99) };

			ArgumentException exception = Assert.Throws<ArgumentException>(() => new KarmaScale(ranks));

			StringAssert.Contains("The karma scale must end at ", exception.Message);
		}

		[TestCase(-100, "classic.karma.1")]
		[TestCase(-31, "classic.karma.1")]
		[TestCase(-30, "classic.karma.2")]
		[TestCase(-1, "classic.karma.2")]
		[TestCase(0, "classic.karma.3")]
		[TestCase(29, "classic.karma.3")]
		[TestCase(30, "classic.karma.4")]
		[TestCase(69, "classic.karma.4")]
		[TestCase(70, "classic.karma.5")]
		[TestCase(100, "classic.karma.5")]
		public void StatusFor_RealScale_MatchesBoundaries(int karma, string expected)
		{
			Assert.AreEqual(expected, RealScale().StatusFor(karma).Id.Value);
		}

		[Test]
		public void RealScale_HasFiveStatuses()
		{
			Assert.AreEqual(5, RealScale().Ranks.Count);
		}

		[Test]
		public void StatusFor_OutOfRange_Throws()
		{
			KarmaScale scale = RealScale();

			Assert.Throws<ArgumentOutOfRangeException>(() => scale.StatusFor(-101));
			Assert.Throws<ArgumentOutOfRangeException>(() => scale.StatusFor(101));
		}

		[Test]
		public void AddKarma_Boundaries_ClampToRange()
		{
			CharacterState state = NewState(95);

			Assert.AreEqual(100, state.AddKarma(50));
			Assert.AreEqual(-100, state.AddKarma(-1000));
			Assert.AreEqual(-100, state.AddKarma(int.MinValue));
			Assert.AreEqual(100, state.AddKarma(int.MaxValue));
		}

		[Test]
		public void AddKarma_CrossingThreshold_ChangesStatus()
		{
			KarmaScale scale = RealScale();
			CharacterState state = NewState(29);

			Assert.AreEqual("classic.karma.3", scale.StatusFor(state.Karma).Id.Value);

			state.AddKarma(1);

			Assert.AreEqual("classic.karma.4", scale.StatusFor(state.Karma).Id.Value);
		}

		[Test]
		public void Scale_UnsortedRows_AreStillResolved()
		{
			KarmaScale scale = Load("b,k,0,100\na,k,-100,-1\n");

			Assert.AreEqual("a", scale.StatusFor(-1).Id.Value);
			Assert.AreEqual("b", scale.StatusFor(0).Id.Value);
		}

		[Test]
		public void Load_Gap_IsRefused()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,-100,-2\nb,k,0,100\n"));

			StringAssert.Contains("b.minKarma", exception.Message);
			StringAssert.Contains("without a status", exception.Message);
		}

		[Test]
		public void Load_Overlap_IsRefused()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,-100,10\nb,k,0,100\n"));

			StringAssert.Contains("overlaps", exception.Message);
		}

		[Test]
		public void Load_ScaleNotReachingMaximum_IsRefused()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,-100,99\n"));

			StringAssert.Contains("must end at 100", exception.Message);
		}

		[Test]
		public void Load_ScaleNotStartingAtMinimum_IsRefused()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,-99,100\n"));

			StringAssert.Contains("without a status", exception.Message);
		}

		[Test]
		public void Load_OutOfRangeRow_ReportsLineIdAndField()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,-100,-1\nb,k,0,101\n"));

			Assert.AreEqual(3, exception.Line);
			StringAssert.Contains("b.maxKarma", exception.Message);
		}

		[Test]
		public void Load_MaxBelowMin_IsRefusedWithLine()
		{
			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => Load("a,k,10,5\n"));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("a.maxKarma", exception.Message);
		}

		[Test]
		public void Load_EmptyTable_IsRefused()
		{
			Assert.Throws<CatalogImportException>(() => Load(string.Empty));
		}

		[Test]
		public void Ranks_CannotBeModifiedThroughCollectionInterface()
		{
			IList<KarmaRankDefinition> list = (IList<KarmaRankDefinition>)RealScale().Ranks;

			Assert.Throws<NotSupportedException>(() => list.Clear());
		}
	}
}
