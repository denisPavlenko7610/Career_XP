using System;

namespace CareerXP
{
	public sealed class TransportSnapshot
	{
		public TransportSnapshot(ContentId? activeTransportId = null)
		{
			if (activeTransportId.HasValue && !activeTransportId.Value.IsValid)
			{
				throw new ArgumentException("The active transport id is invalid", nameof(activeTransportId));
			}

			ActiveTransportId = activeTransportId;
		}

		public ContentId? ActiveTransportId { get; }

		public static TransportSnapshot Empty
		{
			get { return new TransportSnapshot(); }
		}
	}
}