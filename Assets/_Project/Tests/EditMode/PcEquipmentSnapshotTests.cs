using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class PcEquipmentSnapshotTests
	{
		[Test]
		public void Constructor_NullOwnedItemIds_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PcEquipmentSnapshot(null, Array.Empty<ContentId>()));

			Assert.AreEqual("ownedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_NullEquippedItemIds_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => new PcEquipmentSnapshot(Array.Empty<ContentId>(), null));

			Assert.AreEqual("equippedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_InvalidOwnedItemId_ThrowsArgumentException()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new PcEquipmentSnapshot(new[] { default(ContentId) }, Array.Empty<ContentId>()));

			Assert.AreEqual("ownedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_DuplicateOwnedItemId_ThrowsArgumentException()
		{
			ContentId itemId = ContentId.Create("pc.item.cpu");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new PcEquipmentSnapshot(new[] { itemId, itemId }, Array.Empty<ContentId>()));

			Assert.AreEqual("ownedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_InvalidEquippedItemId_ThrowsArgumentException()
		{
			ContentId ownedItemId = ContentId.Create("pc.item.cpu");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new PcEquipmentSnapshot(new[] { ownedItemId }, new[] { default(ContentId) }));

			Assert.AreEqual("equippedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_UnownedEquippedItemId_ThrowsArgumentException()
		{
			ContentId ownedItemId = ContentId.Create("pc.item.cpu");
			ContentId equippedItemId = ContentId.Create("pc.item.gpu");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new PcEquipmentSnapshot(new[] { ownedItemId }, new[] { equippedItemId }));

			Assert.AreEqual("equippedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_DuplicateEquippedItemId_ThrowsArgumentException()
		{
			ContentId itemId = ContentId.Create("pc.item.cpu");
			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new PcEquipmentSnapshot(new[] { itemId }, new[] { itemId, itemId }));

			Assert.AreEqual("equippedItemIds", exception.ParamName);
		}

		[Test]
		public void Constructor_ValidIds_CreatesSnapshot()
		{
			ContentId cpuId = ContentId.Create("pc.item.cpu");
			ContentId gpuId = ContentId.Create("pc.item.gpu");

			PcEquipmentSnapshot snapshot = new PcEquipmentSnapshot(new[] { cpuId, gpuId }, new[] { gpuId });

			CollectionAssert.AreEqual(new[] { cpuId, gpuId }, snapshot.OwnedItemIds);
			CollectionAssert.AreEqual(new[] { gpuId }, snapshot.EquippedItemIds);
		}

		[Test]
		public void Constructor_EmptyIds_CreatesEmptySnapshot()
		{
			PcEquipmentSnapshot snapshot = new PcEquipmentSnapshot(Array.Empty<ContentId>(), Array.Empty<ContentId>());

			Assert.IsEmpty(snapshot.OwnedItemIds);
			Assert.IsEmpty(snapshot.EquippedItemIds);
		}
	}
}