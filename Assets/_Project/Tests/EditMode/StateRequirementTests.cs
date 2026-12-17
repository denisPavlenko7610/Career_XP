using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class StateRequirementTests
	{
		private static ClassicCatalog Catalog
		{
			get
			{
				string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

				return new ClassicCatalogLoader(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8)).Load();
			}
		}

		private static CharacterState State(int satiety, int energy)
		{
			return CharacterState.StartNew(new StartingConfig(0, 0, 0, satiety, energy, 480));
		}

		private static ActionRequirement Requirement(string id)
		{
			return Catalog.Actions.Get(ContentId.Create(id)).Requirements;
		}

		[TestCase(20, 15, RequirementFailure.None)]
		[TestCase(19, 15, RequirementFailure.SatietyTooLow)]
		[TestCase(20, 14, RequirementFailure.EnergyTooLow)]
		[TestCase(100, 100, RequirementFailure.None)]
		[TestCase(0, 0, RequirementFailure.EnergyTooLow)]
		public void Work_BoundaryValues_AreUnambiguous(int satiety, int energy, RequirementFailure expected)
		{
			foreach (string id in new[] { "classic.action.work_1", "classic.action.work_2", "classic.action.work_4" })
			{
				Assert.AreEqual(expected, Requirement(id).Check(State(satiety, energy)), id);
			}
		}

		[Test]
		public void Work_BothLow_ReportsEnergyFirst()
		{
			Assert.AreEqual(RequirementFailure.EnergyTooLow, Requirement("classic.action.work_1").Check(State(5, 5)));
		}

		[Test]
		public void BasicHelp_FoodAid_IsAvailableWhenEverythingIsZero()
		{
			Assert.AreEqual(RequirementFailure.None, Requirement("classic.action.food_aid").Check(State(0, 0)));
		}

		[Test]
		public void BasicHelp_FoodAid_IsRefusedOnlyWhenFull()
		{
			ActionRequirement aid = Requirement("classic.action.food_aid");

			Assert.AreEqual(RequirementFailure.None, aid.Check(State(99, 85)));
			Assert.AreEqual(RequirementFailure.SatietyTooHigh, aid.Check(State(100, 85)));
		}

		[Test]
		public void Study_IsAlwaysAvailable()
		{
			Assert.AreEqual(RequirementFailure.None, Requirement("classic.action.study").Check(State(0, 0)));
		}

		[Test]
		public void RealWorkThresholds_MatchBalanceConfiguration()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));
			CatalogTable balance = CatalogTable.Parse("Balance/Classic.csv", File.ReadAllText(Path.Combine(root, "Balance/Classic.csv"), Encoding.UTF8), "id", "value");
			ActionRequirement work = Requirement("classic.action.work_1");

			foreach (CatalogRow row in balance.Rows)
			{
				if (row.GetString("id") == "minWorkSatiety")
				{
					Assert.AreEqual(row.GetInt("value"), work.MinimumSatiety);
				}

				if (row.GetString("id") == "minWorkEnergy")
				{
					Assert.AreEqual(row.GetInt("value"), work.MinimumEnergy);
				}
			}
		}

		[Test]
		public void Check_DoesNotChangeState()
		{
			CharacterState state = State(19, 14);

			Requirement("classic.action.work_1").Check(state);

			Assert.AreEqual(19, state.Satiety);
			Assert.AreEqual(14, state.Energy);
		}

		[Test]
		public void Check_NullState_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => Requirement("classic.action.work_1").Check(null));
		}

		[Test]
		public void Check_CustomMaximum_UsesInclusiveBound()
		{
			ActionRequirement requirement = new ActionRequirement(ContentId.Create("test.action"), 0, 0, 50);

			Assert.AreEqual(RequirementFailure.None, requirement.Check(State(50, 10)));
			Assert.AreEqual(RequirementFailure.SatietyTooHigh, requirement.Check(State(51, 10)));
		}
	}
}
