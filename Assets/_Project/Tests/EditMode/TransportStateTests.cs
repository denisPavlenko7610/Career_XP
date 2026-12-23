using System;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class TransportStateTests
	{
		[Test]
		public void SetActiveTransport_NullCatalog_ThrowsArgumentNullExceptionWithoutChangingState()
		{
			ContentId activeTransportId = ContentId.Create("test.transport.active");
			ContentId requestedTransportId = ContentId.Create("test.transport.requested");
			TransportState state = new TransportState(new TransportSnapshot(activeTransportId));

			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
				() => state.SetActiveTransport(requestedTransportId, null));

			Assert.AreEqual("catalog", exception.ParamName);
			Assert.AreEqual(activeTransportId, state.ActiveTransportId.Value);
		}
	}
}