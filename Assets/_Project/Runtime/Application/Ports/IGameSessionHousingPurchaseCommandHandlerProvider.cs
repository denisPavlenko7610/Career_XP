namespace CareerXP
{
	public interface IGameSessionHousingPurchaseCommandHandlerProvider
	{
		bool TryGetHandler(out HousingPurchaseCommandHandler handler);
	}
}