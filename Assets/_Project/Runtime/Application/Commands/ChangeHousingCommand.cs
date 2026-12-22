using System;

namespace CareerXP
{
	public readonly struct ChangeHousingCommand
	{
		public ChangeHousingCommand(ContentId housingId, Guid operationId)
		{
			HousingId = housingId;
			OperationId = operationId;
		}

		public ContentId HousingId { get; }

		public Guid OperationId { get; }
	}
}