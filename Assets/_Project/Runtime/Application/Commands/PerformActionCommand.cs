using System;

namespace CareerXP
{
	public readonly struct PerformActionCommand
	{
		public PerformActionCommand(ContentId actionId, int durationMinutes, Guid operationId)
		{
			ActionId = actionId;
			DurationMinutes = durationMinutes;
			OperationId = operationId;
		}

		public ContentId ActionId { get; }

		public int DurationMinutes { get; }

		public Guid OperationId { get; }
	}
}
