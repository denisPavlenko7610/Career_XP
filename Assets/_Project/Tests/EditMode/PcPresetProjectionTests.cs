using System;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcPresetProjectionTests
	{
		private static PcPresetProjection CreateProjection(
			ContentId id,
			string nameKey,
			int tier,
			long expectedPriceMinor,
			int expectedRating,
			bool isCurrentConfiguration)
		{
			ConstructorInfo constructor = typeof(PcPresetProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(ContentId),
					typeof(string),
					typeof(int),
					typeof(long),
					typeof(int),
					typeof(bool)
				},
				null);
			Assert.IsNotNull(constructor, "PcPresetProjection constructor was not found");

			return (PcPresetProjection)constructor.Invoke(new object[]
			{
				id,
				nameKey,
				tier,
				expectedPriceMinor,
				expectedRating,
				isCurrentConfiguration
			});
		}

		private static TException AssertConstructorThrows<TException>(
			ContentId id,
			string nameKey,
			int tier,
			long expectedPriceMinor,
			int expectedRating,
			bool isCurrentConfiguration)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(id, nameKey, tier, expectedPriceMinor, expectedRating, isCurrentConfiguration));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidValues_ProjectsProperties()
		{
			ContentId id = ContentId.Create("classic.preset.test");
			PcPresetProjection projection = CreateProjection(id, "preset.name", 3, 12500, 84, true);

			Assert.AreEqual(id, projection.Id);
			Assert.AreEqual("preset.name", projection.NameKey);
			Assert.AreEqual(3, projection.Tier);
			Assert.AreEqual(12500L, projection.ExpectedPriceMinor);
			Assert.AreEqual(84, projection.ExpectedRating);
			Assert.IsTrue(projection.IsCurrentConfiguration);
		}

		[Test]
		public void Constructor_MinimumValidValues_ProjectsProperties()
		{
			ContentId id = ContentId.Create("classic.preset.test");
			PcPresetProjection projection = CreateProjection(id, "preset.name", 1, 0, 0, false);

			Assert.AreEqual(id, projection.Id);
			Assert.AreEqual("preset.name", projection.NameKey);
			Assert.AreEqual(1, projection.Tier);
			Assert.AreEqual(0L, projection.ExpectedPriceMinor);
			Assert.AreEqual(0, projection.ExpectedRating);
			Assert.IsFalse(projection.IsCurrentConfiguration);
		}

		[Test]
		public void Constructor_InvalidId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				default(ContentId),
				"preset.name",
				1,
				0,
				0,
				false);

			Assert.AreEqual("id", exception.ParamName);
			StringAssert.StartsWith("Preset id must be valid", exception.Message);
		}

		[Test]
		public void Constructor_WhitespaceNameKey_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				ContentId.Create("classic.preset.test"),
				" \t\r\n",
				1,
				0,
				0,
				false);

			Assert.AreEqual("nameKey", exception.ParamName);
			StringAssert.StartsWith("Preset name key must not be empty", exception.Message);
		}

		[Test]
		public void Constructor_ZeroTier_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.preset.test"),
				"preset.name",
				0,
				0,
				0,
				false);

			Assert.AreEqual("tier", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeTier_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.preset.test"),
				"preset.name",
				-1,
				0,
				0,
				false);

			Assert.AreEqual("tier", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeExpectedPriceMinor_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.preset.test"),
				"preset.name",
				1,
				-1,
				0,
				false);

			Assert.AreEqual("expectedPriceMinor", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeExpectedRating_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				ContentId.Create("classic.preset.test"),
				"preset.name",
				1,
				0,
				-1,
				false);

			Assert.AreEqual("expectedRating", exception.ParamName);
		}
	}
}