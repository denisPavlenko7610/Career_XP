using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentSlotProjectionTests
	{
		private static PcEquipmentSlotProjection CreateProjection(
			PcEquipmentSlot slot,
			ContentId? currentItemId,
			string currentItemNameKey,
			int currentItemTier,
			decimal currentRatingPoints,
			IEnumerable<PcEquipmentItemProjection> items)
		{
			ConstructorInfo constructor = typeof(PcEquipmentSlotProjection).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new Type[]
				{
					typeof(PcEquipmentSlot),
					typeof(ContentId?),
					typeof(string),
					typeof(int),
					typeof(decimal),
					typeof(IEnumerable<PcEquipmentItemProjection>)
				},
				null);
			Assert.IsNotNull(constructor, "PcEquipmentSlotProjection constructor was not found");

			return (PcEquipmentSlotProjection)constructor.Invoke(new object[]
			{
				slot,
				currentItemId,
				currentItemNameKey,
				currentItemTier,
				currentRatingPoints,
				items
			});
		}

		private static TException AssertConstructorThrows<TException>(
			PcEquipmentSlot slot,
			ContentId? currentItemId,
			string currentItemNameKey,
			int currentItemTier,
			decimal currentRatingPoints,
			IEnumerable<PcEquipmentItemProjection> items)
			where TException : Exception
		{
			TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(
				() => CreateProjection(
					slot,
					currentItemId,
					currentItemNameKey,
					currentItemTier,
					currentRatingPoints,
					items));
			TException exception = invocationException.InnerException as TException;

			Assert.IsNotNull(exception);

			return exception;
		}

		[Test]
		public void Constructor_ValidEquippedSlot_ProjectsProperties()
		{
			ContentId itemId = ContentId.Create("classic.pc.item.test");
			PcEquipmentSlotProjection projection = CreateProjection(
				PcEquipmentSlot.Cpu,
				itemId,
				"pc.item.test",
				2,
				1.25m,
				new PcEquipmentItemProjection[0]);

			Assert.AreEqual(PcEquipmentSlot.Cpu, projection.Slot);
			Assert.AreEqual(itemId, projection.CurrentItemId);
			Assert.AreEqual("pc.item.test", projection.CurrentItemNameKey);
			Assert.AreEqual(2, projection.CurrentItemTier);
			Assert.AreEqual(1.25m, projection.CurrentRatingPoints);
			Assert.AreEqual(0, projection.Items.Count);
		}

		[Test]
		public void Constructor_ZeroValuesForEmptySlot_AreAccepted()
		{
			PcEquipmentSlotProjection projection = CreateProjection(
				PcEquipmentSlot.Cpu,
				null,
				string.Empty,
				0,
				0m,
				new PcEquipmentItemProjection[0]);

			Assert.AreEqual(PcEquipmentSlot.Cpu, projection.Slot);
			Assert.IsFalse(projection.CurrentItemId.HasValue);
			Assert.AreEqual(string.Empty, projection.CurrentItemNameKey);
			Assert.AreEqual(0, projection.CurrentItemTier);
			Assert.AreEqual(0m, projection.CurrentRatingPoints);
			Assert.AreEqual(0, projection.Items.Count);
		}

		[Test]
		public void Constructor_UndefinedSlot_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				(PcEquipmentSlot)int.MaxValue,
				null,
				string.Empty,
				0,
				0m,
				new PcEquipmentItemProjection[0]);

			Assert.AreEqual("slot", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeCurrentRatingPoints_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				PcEquipmentSlot.Cpu,
				null,
				string.Empty,
				0,
				-0.01m,
				new PcEquipmentItemProjection[0]);

			Assert.AreEqual("currentRatingPoints", exception.ParamName);
		}

		[Test]
		public void Constructor_NegativeCurrentItemTier_ThrowsArgumentOutOfRangeException()
		{
			ArgumentOutOfRangeException exception = AssertConstructorThrows<ArgumentOutOfRangeException>(
				PcEquipmentSlot.Cpu,
				null,
				string.Empty,
				-1,
				0m,
				new PcEquipmentItemProjection[0]);

			Assert.AreEqual("currentItemTier", exception.ParamName);
		}

		[Test]
		public void Constructor_NullItems_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = AssertConstructorThrows<ArgumentNullException>(
				PcEquipmentSlot.Cpu,
				null,
				string.Empty,
				0,
				0m,
				null);

			Assert.AreEqual("items", exception.ParamName);
		}

		[Test]
		public void Constructor_ItemIdWithoutNameKey_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				PcEquipmentSlot.Cpu,
				ContentId.Create("classic.pc.item.test"),
				null,
				1,
				0m,
				new PcEquipmentItemProjection[0]);

			StringAssert.StartsWith("Current item id, name key and tier must be provided together", exception.Message);
		}

		[Test]
		public void Constructor_ItemNameKeyWithoutId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				PcEquipmentSlot.Cpu,
				null,
				"pc.item.test",
				0,
				0m,
				new PcEquipmentItemProjection[0]);

			StringAssert.StartsWith("Current item id, name key and tier must be provided together", exception.Message);
		}

		[Test]
		public void Constructor_ItemTierWithoutId_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				PcEquipmentSlot.Cpu,
				null,
				string.Empty,
				1,
				0m,
				new PcEquipmentItemProjection[0]);

			StringAssert.StartsWith("Current item id, name key and tier must be provided together", exception.Message);
		}

		[Test]
		public void Constructor_ItemIdAndNameKeyWithoutTier_ThrowsArgumentException()
		{
			ArgumentException exception = AssertConstructorThrows<ArgumentException>(
				PcEquipmentSlot.Cpu,
				ContentId.Create("classic.pc.item.test"),
				"pc.item.test",
				0,
				0m,
				new PcEquipmentItemProjection[0]);

			StringAssert.StartsWith("Current item id, name key and tier must be provided together", exception.Message);
		}
	}
}