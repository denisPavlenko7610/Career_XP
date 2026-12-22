namespace CareerXP
{
	public interface IGameSessionAdRewardCommandHandlerProvider
	{
		bool TryGetHandler(out AdRewardCommandHandler handler);
	}
}
