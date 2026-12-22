using System;

namespace CareerXP
{
	public sealed class TransportState
	{
		private TransportSnapshot _snapshot;

		public TransportState(TransportSnapshot snapshot = null)
		{
			_snapshot = snapshot ?? TransportSnapshot.Empty;
		}

		public ContentId? ActiveTransportId
		{
			get { return _snapshot.ActiveTransportId; }
		}

		public TransportSnapshot Capture()
		{
			return _snapshot;
		}

		public void Restore(TransportSnapshot snapshot)
		{
			_snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
		}

		public bool SetActiveTransport(ContentId? transportId, ContentCatalog<TransportDefinition> catalog)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (transportId.HasValue && !catalog.Contains(transportId.Value))
			{
				return false;
			}

			_snapshot = new TransportSnapshot(transportId);

			return true;
		}

		public bool Sell(ContentId transportId)
		{
			if (!_snapshot.ActiveTransportId.HasValue || _snapshot.ActiveTransportId.Value != transportId)
			{
				return false;
			}

			_snapshot = TransportSnapshot.Empty;

			return true;
		}
	}
}