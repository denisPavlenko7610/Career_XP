namespace CareerXP
{
	public interface IGameSessionActionCommandHandlerProvider
	{
		bool TryGetHandler(out ActionCommandHandler handler);
	}
}