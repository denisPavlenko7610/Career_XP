namespace CareerXP
{
	public interface IGameSessionBankTransferCommandHandlerProvider
	{
		bool TryGetHandler(out BankTransferCommandHandler handler);
	}
}