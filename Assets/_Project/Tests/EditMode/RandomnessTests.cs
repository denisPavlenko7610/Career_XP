using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class RandomnessTests
	{
		private static string RuntimeRoot
		{
			get { return Path.Combine(UnityEngine.Application.dataPath, "_Project", "Runtime"); }
		}

		private static List<int> Draw(GameRandom random, int count)
		{
			List<int> values = new List<int>();

			for (int i = 0; i < count; i++)
			{
				values.Add(random.Next(1000));
			}

			return values;
		}

		[Test]
		public void SameSeed_GivesSameSequence()
		{
			CollectionAssert.AreEqual(Draw(GameRandom.FromSeed(42), 50), Draw(GameRandom.FromSeed(42), 50));
		}

		[Test]
		public void DifferentSeeds_GiveDifferentSequences()
		{
			CollectionAssert.AreNotEqual(Draw(GameRandom.FromSeed(1), 20), Draw(GameRandom.FromSeed(2), 20));
		}

		[Test]
		public void KnownSeed_ProducesFixedFirstValues()
		{
			GameRandom random = GameRandom.FromSeed(0);

			Assert.AreEqual(0xE220A8397B1DCDAFUL, random.NextUInt64());
			Assert.AreEqual(0x6E789E6AA1B965F4UL, random.NextUInt64());
		}

		[Test]
		public void RestoredState_ContinuesTheSameSequence()
		{
			GameRandom original = GameRandom.FromSeed(7);

			Draw(original, 13);

			GameRandom restored = GameRandom.FromState(original.State);

			CollectionAssert.AreEqual(Draw(original, 30), Draw(restored, 30));
		}

		[Test]
		public void SameSeedAndCommands_GiveSameResultsAndLog()
		{
			string first = RunScenario(99);
			string second = RunScenario(99);

			Assert.AreEqual(first, second);
			Assert.AreNotEqual(first, RunScenario(100));
		}

		private static string RunScenario(long seed)
		{
			GameRandom random = GameRandom.FromSeed(seed);
			CommandLog log = new CommandLog();
			long minute = 480;

			for (int i = 0; i < 20; i++)
			{
				bool success = random.Chance(5000);

				log.Record(minute, "gamble", success ? CommandOutcome.Success : CommandOutcome.Refused, random.Range(10, 20).ToString());
				minute += 60;
			}

			System.Text.StringBuilder builder = new System.Text.StringBuilder();

			foreach (CommandLogEntry entry in log.Snapshot())
			{
				builder.Append(entry.Sequence).Append(':').Append(entry.Minute).Append(':').Append(entry.Outcome).Append(':').Append(entry.Detail).Append(';');
			}

			return builder.ToString();
		}

		[Test]
		public void Next_StaysInsideBoundsAndCoversAllValues()
		{
			GameRandom random = GameRandom.FromSeed(5);
			HashSet<int> seen = new HashSet<int>();

			for (int i = 0; i < 500; i++)
			{
				int value = random.Next(6);

				Assert.That(value, Is.InRange(0, 5));
				seen.Add(value);
			}

			Assert.AreEqual(6, seen.Count);
		}

		[Test]
		public void Next_OfOne_AlwaysReturnsZero()
		{
			Assert.AreEqual(0, GameRandom.FromSeed(3).Next(1));
		}

		[Test]
		public void Range_NegativeBounds_StaysInside()
		{
			GameRandom random = GameRandom.FromSeed(8);

			for (int i = 0; i < 200; i++)
			{
				Assert.That(random.Range(-5, 5), Is.InRange(-5, 4));
			}
		}

		[Test]
		public void Chance_Extremes_AreDeterministic()
		{
			GameRandom random = GameRandom.FromSeed(11);

			for (int i = 0; i < 100; i++)
			{
				Assert.IsFalse(random.Chance(0));
				Assert.IsTrue(random.Chance(10000));
			}
		}

		[Test]
		public void InvalidArguments_AreRefused()
		{
			GameRandom random = GameRandom.FromSeed(1);

			Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(0));
			Assert.Throws<ArgumentOutOfRangeException>(() => random.Next(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => random.Range(5, 5));
			Assert.Throws<ArgumentOutOfRangeException>(() => random.Range(int.MinValue, int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => random.Chance(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => random.Chance(10001));
		}

		[Test]
		public void Log_RecordsOrderedEntriesWithSequence()
		{
			CommandLog log = new CommandLog();

			log.Record(480, "study", CommandOutcome.Success, "xp 12");
			log.Record(540, "work_1", CommandOutcome.Refused, "EnergyTooLow");

			IReadOnlyList<CommandLogEntry> entries = log.Snapshot();

			Assert.AreEqual(2, entries.Count);
			Assert.AreEqual(1, entries[0].Sequence);
			Assert.AreEqual("study", entries[0].Command);
			Assert.AreEqual(2, entries[1].Sequence);
			Assert.AreEqual(CommandOutcome.Refused, entries[1].Outcome);
			Assert.AreEqual("EnergyTooLow", entries[1].Detail);
		}

		[Test]
		public void Log_OverCapacity_DropsOldestButKeepsSequence()
		{
			CommandLog log = new CommandLog(3);

			for (int i = 0; i < 5; i++)
			{
				log.Record(i, "c" + i, CommandOutcome.Success);
			}

			IReadOnlyList<CommandLogEntry> entries = log.Snapshot();

			Assert.AreEqual(3, log.Count);
			Assert.AreEqual(5, log.TotalRecorded);
			Assert.AreEqual(3, entries[0].Sequence);
			Assert.AreEqual(5, entries[2].Sequence);
		}

		[Test]
		public void Log_SnapshotCannotBeUsedToModifyTheLog()
		{
			CommandLog log = new CommandLog();

			log.Record(0, "a", CommandOutcome.Success);

			IList<CommandLogEntry> snapshot = (IList<CommandLogEntry>)log.Snapshot();

			Assert.Throws<NotSupportedException>(() => snapshot.Clear());
			Assert.AreEqual(1, log.Count);
		}

		[Test]
		public void Log_InvalidArguments_AreRefused()
		{
			CommandLog log = new CommandLog();

			Assert.Throws<ArgumentOutOfRangeException>(() => new CommandLog(0));
			Assert.Throws<ArgumentOutOfRangeException>(() => log.Record(-1, "a", CommandOutcome.Success));
			Assert.Throws<ArgumentException>(() => log.Record(0, " ", CommandOutcome.Success));
			Assert.AreEqual(0, log.TotalRecorded);
		}

		[Test]
		public void Presentation_DoesNotUseGameRandom()
		{
			foreach (string file in Directory.GetFiles(Path.Combine(RuntimeRoot, "Presentation"), "*.cs", SearchOption.AllDirectories))
			{
				StringAssert.DoesNotContain("GameRandom", File.ReadAllText(file), file);
			}
		}

		[Test]
		public void PureLayers_DoNotUseSystemRandomOrWallClock()
		{
			string[] forbidden = { "System.Random", "new Random(", "UnityEngine.Random", "DateTime.Now", "DateTime.UtcNow", "Environment.TickCount" };

			foreach (string layer in new[] { "Gameplay", "Application" })
			{
				foreach (string file in Directory.GetFiles(Path.Combine(RuntimeRoot, layer), "*.cs", SearchOption.AllDirectories))
				{
					string text = File.ReadAllText(file);

					foreach (string token in forbidden)
					{
						StringAssert.DoesNotContain(token, text, file);
					}
				}
			}
		}
	}
}
