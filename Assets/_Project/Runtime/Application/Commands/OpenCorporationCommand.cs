using System;

namespace CareerXP
{
	public readonly struct OpenCorporationCommand
	{
		public OpenCorporationCommand(Guid operationId)
		{
			OperationId = operationId;
		}

		public Guid OperationId { get; }
	}
}