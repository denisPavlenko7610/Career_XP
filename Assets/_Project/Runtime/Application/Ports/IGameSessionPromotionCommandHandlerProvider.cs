namespace CareerXP
{
	public interface IGameSessionPromotionCommandHandlerProvider
	{
		bool TryGetHandler(out PromotionCommandHandler handler);
	}
}