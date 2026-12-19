using System;

namespace CareerXP
{
	public readonly struct PerformGigCommand
	{
		public PerformGigCommand(ContentId gigId, Guid operationId)
		{
			GigId = gigId;
			OperationId = operationId;
		}

		public ContentId GigId { get; }

		public Guid OperationId { get; }
	}
}