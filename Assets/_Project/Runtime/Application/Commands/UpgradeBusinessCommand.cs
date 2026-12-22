using System;

namespace CareerXP
{
	public readonly struct UpgradeBusinessCommand
	{
		public UpgradeBusinessCommand(ContentId businessId, Guid operationId)
		{
			BusinessId = businessId;
			OperationId = operationId;
		}

		public ContentId BusinessId { get; }

		public Guid OperationId { get; }
	}
}