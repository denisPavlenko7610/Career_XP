using System;

namespace CareerXP
{
	public enum PcEquipmentTradeKind
	{
		Purchase,
		Sell
	}

	public readonly struct PcEquipmentTradeCommand
	{
		public PcEquipmentTradeCommand(PcEquipmentTradeKind kind, ContentId equipmentId, Guid operationId)
		{
			Kind = kind;
			EquipmentId = equipmentId;
			OperationId = operationId;
		}

		public PcEquipmentTradeKind Kind { get; }

		public ContentId EquipmentId { get; }

		public Guid OperationId { get; }
	}
}