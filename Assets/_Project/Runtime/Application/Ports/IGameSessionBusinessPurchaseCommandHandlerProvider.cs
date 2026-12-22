namespace CareerXP
{
	public interface IGameSessionBusinessPurchaseCommandHandlerProvider
	{
		bool TryGetHandler(out BusinessPurchaseCommandHandler handler);
	}
}