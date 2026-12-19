using System;

namespace CareerXP
{
	public enum BankTransferDirection
	{
		Deposit,
		Withdraw
	}

	public readonly struct BankTransferCommand
	{
		public BankTransferCommand(BankTransferDirection direction, string amountCents, Guid operationId)
			: this(direction, amountCents, false, operationId)
		{
		}

		private BankTransferCommand(BankTransferDirection direction, string amountCents, bool isAll, Guid operationId)
		{
			Direction = direction;
			AmountCents = amountCents;
			IsAll = isAll;
			OperationId = operationId;
		}

		public BankTransferDirection Direction { get; }

		public string AmountCents { get; }

		public bool IsAll { get; }

		public Guid OperationId { get; }

		public static BankTransferCommand TransferAll(BankTransferDirection direction, Guid operationId)
		{
			return new BankTransferCommand(direction, string.Empty, true, operationId);
		}
	}
}