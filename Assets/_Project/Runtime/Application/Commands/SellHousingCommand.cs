using System;

namespace CareerXP
{
	public readonly struct SellHousingCommand
	{
		public SellHousingCommand(ContentId housingId, bool isConfirmed, Guid operationId)
		{
			HousingId = housingId;
			IsConfirmed = isConfirmed;
			OperationId = operationId;
		}

		public ContentId HousingId { get; }

		public bool IsConfirmed { get; }

		public Guid OperationId { get; }
	}
}