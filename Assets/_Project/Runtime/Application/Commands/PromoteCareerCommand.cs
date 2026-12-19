using System;

namespace CareerXP
{
	public readonly struct PromoteCareerCommand
	{
		public PromoteCareerCommand(ContentId targetRankId, Guid operationId)
		{
			TargetRankId = targetRankId;
			OperationId = operationId;
		}

		public ContentId TargetRankId { get; }

		public Guid OperationId { get; }
	}
}