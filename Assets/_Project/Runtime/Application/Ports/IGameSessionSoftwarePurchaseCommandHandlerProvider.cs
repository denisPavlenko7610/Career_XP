namespace CareerXP
{
	public interface IGameSessionSoftwarePurchaseCommandHandlerProvider
	{
		bool TryGetHandler(out SoftwarePurchaseCommandHandler handler);
	}
}