using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportSnapshotTests
	{
		[Test]
		public void Constructor_InvalidActiveTransportId_ThrowsArgumentException()
		{
			ContentId invalidTransportId = default(ContentId);

			ArgumentException exception = Assert.Throws<ArgumentException>(
				() => new TransportSnapshot(invalidTransportId));

			Assert.AreEqual("activeTransportId", exception.ParamName);
			StringAssert.StartsWith("The active transport id is invalid", exception.Message);
		}

		[Test]
		public void Constructor_NullActiveTransportId_CreatesSnapshotWithoutActiveTransport()
		{
			TransportSnapshot snapshot = new TransportSnapshot();

			Assert.IsFalse(snapshot.ActiveTransportId.HasValue);
		}

		[Test]
		public void Constructor_ValidActiveTransportId_CreatesSnapshot()
		{
			ContentId activeTransportId = ContentId.Create("classic.transport.01");

			TransportSnapshot snapshot = new TransportSnapshot(activeTransportId);

			Assert.AreEqual(activeTransportId, snapshot.ActiveTransportId);
		}
	}
}