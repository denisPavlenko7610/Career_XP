namespace CareerXP
{
	public interface IGameSessionBusinessUpgradeCommandHandlerProvider
	{
		bool TryGetHandler(out BusinessUpgradeCommandHandler handler);
	}
}