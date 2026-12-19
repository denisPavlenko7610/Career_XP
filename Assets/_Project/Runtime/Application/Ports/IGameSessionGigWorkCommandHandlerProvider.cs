namespace CareerXP
{
	public interface IGameSessionGigWorkCommandHandlerProvider
	{
		bool TryGetHandler(out GigWorkCommandHandler handler);
	}
}