using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class EnergyTests
	{
		private static CharacterState NewState(int energy = 85)
		{
			return CharacterState.StartNew(new StartingConfig(15000, 0, 0, 80, energy, 480));
		}

		private static ClassicCatalog RealCatalog()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			return new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8)).Load();
		}

		[Test]
		public void Apply_RealStudyAction_SpendsConfiguredEnergy()
		{
			ActionDefinition study = RealCatalog().Actions.Get(ContentId.Create("classic.action.study"));
			CharacterState state = NewState();

			bool applied = state.TryApplyEnergy(study.EnergyDelta);

			Assert.IsTrue(applied);
			Assert.AreEqual(80, state.Energy);
		}

		[Test]
		public void Apply_RealRest_RestoresConfiguredEnergy()
		{
			RestDefinition rest = RealCatalog().Rest.All[0];
			CharacterState state = NewState(40);

			state.TryApplyEnergy(rest.EnergyGain);

			Assert.AreEqual(40 + rest.EnergyGain, state.Energy);
		}

		[Test]
		public void Apply_RestAboveMaximum_ClampsAtHundred()
		{
			CharacterState state = NewState(90);

			Assert.IsTrue(state.TryApplyEnergy(85));
			Assert.AreEqual(100, state.Energy);
		}

		[Test]
		public void Apply_HugeRestore_DoesNotOverflow()
		{
			CharacterState state = NewState(90);

			Assert.IsTrue(state.TryApplyEnergy(int.MaxValue));
			Assert.AreEqual(100, state.Energy);
		}

		[Test]
		public void Apply_CostEqualToEnergy_IsAllowedAndReachesZero()
		{
			CharacterState state = NewState(8);

			Assert.IsTrue(state.TryApplyEnergy(-8));
			Assert.AreEqual(0, state.Energy);
		}

		[Test]
		public void Apply_CostAboveEnergy_IsRefusedAndStateUnchanged()
		{
			CharacterState state = NewState(7);

			Assert.IsFalse(state.CanApplyEnergy(-8));
			Assert.IsFalse(state.TryApplyEnergy(-8));
			Assert.AreEqual(7, state.Energy);
		}

		[Test]
		public void Apply_AtZeroEnergy_AnyCostIsRefusedButRestWorks()
		{
			CharacterState state = NewState(0);

			Assert.IsFalse(state.TryApplyEnergy(-1));
			Assert.IsTrue(state.TryApplyEnergy(25));
			Assert.AreEqual(25, state.Energy);
		}

		[Test]
		public void Apply_MinimumIntCost_IsRefusedWithoutOverflow()
		{
			CharacterState state = NewState(100);

			Assert.IsFalse(state.TryApplyEnergy(int.MinValue));
			Assert.AreEqual(100, state.Energy);
		}

		[Test]
		public void Apply_ZeroDelta_ChangesNothing()
		{
			CharacterState state = NewState();

			Assert.IsTrue(state.TryApplyEnergy(0));
			Assert.AreEqual(85, state.Energy);
		}

		[Test]
		public void Apply_RepeatedWork_StopsWhenEnergyRunsOut()
		{
			CharacterState state = NewState(20);
			int done = 0;

			while (state.TryApplyEnergy(-8))
			{
				done++;
			}

			Assert.AreEqual(2, done);
			Assert.AreEqual(4, state.Energy);
		}
	}
}
