using System;

namespace CareerXP
{
	public readonly struct SoftwarePurchaseCommand
	{
		public SoftwarePurchaseCommand(ContentId softwareId, Guid operationId)
		{
			SoftwareId = softwareId;
			OperationId = operationId;
		}

		public ContentId SoftwareId { get; }

		public Guid OperationId { get; }
	}
}