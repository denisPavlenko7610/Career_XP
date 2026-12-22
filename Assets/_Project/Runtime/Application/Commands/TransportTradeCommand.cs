using System;

namespace CareerXP
{
	public readonly struct TransportTradeCommand
	{
		public TransportTradeCommand(ContentId transportId, TransportTradeAction action, bool isConfirmed, Guid operationId)
		{
			TransportId = transportId;
			Action = action;
			IsConfirmed = isConfirmed;
			OperationId = operationId;
		}

		public ContentId TransportId { get; }

		public TransportTradeAction Action { get; }

		public bool IsConfirmed { get; }

		public Guid OperationId { get; }
	}
}