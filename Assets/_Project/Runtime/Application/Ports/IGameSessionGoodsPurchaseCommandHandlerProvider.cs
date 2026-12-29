namespace CareerXP
{
	public interface IGameSessionGoodsPurchaseCommandHandlerProvider
	{
		bool TryGetHandler(out GoodsPurchaseCommandHandler handler);
	}
}
