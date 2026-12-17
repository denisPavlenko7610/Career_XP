using System;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class SatietyTests
	{
		private const int Rate = 3;

		private static CharacterState NewState(int satiety = 80)
		{
			return CharacterState.StartNew(new StartingConfig(15000, 0, 0, satiety, 85, 480));
		}

		[Test]
		public void Config_RealBalanceData_LossIsThreePerHour()
		{
			string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

			NeedsConfig config = NeedsConfigLoader.Load(path => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));

			Assert.AreEqual(3, config.SatietyLossPerHour);
		}

		[Test]
		public void Decay_OneHour_LosesThreePoints()
		{
			CharacterState state = NewState();

			int lost = state.DecaySatiety(60, Rate);

			Assert.AreEqual(3, lost);
			Assert.AreEqual(77, state.Satiety);
			Assert.AreEqual(0, state.SatietyRemainder);
		}

		[Test]
		public void Decay_TwoThirtyMinuteActions_EqualOneHour()
		{
			CharacterState split = NewState();
			CharacterState whole = NewState();

			split.DecaySatiety(30, Rate);
			split.DecaySatiety(30, Rate);
			whole.DecaySatiety(60, Rate);

			Assert.AreEqual(whole.Satiety, split.Satiety);
			Assert.AreEqual(whole.SatietyRemainder, split.SatietyRemainder);
		}

		[Test]
		public void Decay_ShortSlices_KeepFractionalRemainder()
		{
			CharacterState state = NewState();

			state.DecaySatiety(10, Rate);

			Assert.AreEqual(80, state.Satiety);
			Assert.AreEqual(30, state.SatietyRemainder);

			state.DecaySatiety(10, Rate);

			Assert.AreEqual(79, state.Satiety);
			Assert.AreEqual(0, state.SatietyRemainder);
		}

		[Test]
		public void Decay_ManySingleMinutes_EqualOneLongSpan()
		{
			CharacterState minutes = NewState();
			CharacterState span = NewState();

			for (int i = 0; i < 457; i++)
			{
				minutes.DecaySatiety(1, Rate);
			}

			span.DecaySatiety(457, Rate);

			Assert.AreEqual(span.Satiety, minutes.Satiety);
			Assert.AreEqual(span.SatietyRemainder, minutes.SatietyRemainder);
		}

		[Test]
		public void Decay_BelowZero_ClampsAtZeroAndDropsRemainder()
		{
			CharacterState state = NewState(5);

			int lost = state.DecaySatiety(600, Rate);

			Assert.AreEqual(5, lost);
			Assert.AreEqual(0, state.Satiety);
			Assert.AreEqual(0, state.SatietyRemainder);
		}

		[Test]
		public void Decay_ExactlyToZero_ReportsFullLoss()
		{
			CharacterState state = NewState(3);

			Assert.AreEqual(3, state.DecaySatiety(60, Rate));
			Assert.AreEqual(0, state.Satiety);
		}

		[Test]
		public void Decay_ZeroMinutesOrZeroRate_ChangesNothing()
		{
			CharacterState state = NewState();

			Assert.AreEqual(0, state.DecaySatiety(0, Rate));
			Assert.AreEqual(0, state.DecaySatiety(600, 0));
			Assert.AreEqual(80, state.Satiety);
		}

		[Test]
		public void Decay_HugeDuration_DoesNotOverflow()
		{
			CharacterState state = NewState();

			state.DecaySatiety(long.MaxValue, Rate);

			Assert.AreEqual(0, state.Satiety);
		}

		[Test]
		public void Decay_NegativeArguments_AreRefusedWithoutChange()
		{
			CharacterState state = NewState();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.DecaySatiety(-1, Rate));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.DecaySatiety(10, -1));
			Assert.AreEqual(80, state.Satiety);
		}

		[Test]
		public void AddSatiety_AboveMaximum_ClampsAtHundred()
		{
			CharacterState state = NewState(95);

			state.AddSatiety(50);

			Assert.AreEqual(100, state.Satiety);
		}

		[Test]
		public void AddSatiety_BelowZero_ClampsAtZero()
		{
			CharacterState state = NewState(10);

			state.AddSatiety(-50);
			state.AddSatiety(int.MinValue);

			Assert.AreEqual(0, state.Satiety);
		}

		[Test]
		public void AddSatiety_Normal_KeepsRemainder()
		{
			CharacterState state = NewState();

			state.DecaySatiety(10, Rate);
			state.AddSatiety(15);

			Assert.AreEqual(95, state.Satiety);
			Assert.AreEqual(30, state.SatietyRemainder);
		}

		[Test]
		public void NeedsConfig_OutOfRange_IsRefused()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsConfig(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsConfig(101));
			Assert.AreEqual(0, new NeedsConfig(0).SatietyLossPerHour);
		}

		[Test]
		public void Load_InvalidRate_ReportsFileLineAndField()
		{
			string text = "id,value,unit\nsatietyLossPerHour,-3,point\n";

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => NeedsConfigLoader.Load(path => text));

			Assert.AreEqual(2, exception.Line);
			StringAssert.Contains("satietyLossPerHour", exception.Message);
		}
	}
}
