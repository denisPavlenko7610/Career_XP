namespace CareerXP
{
	public interface IGameSessionCommandHandlerProvider<THandler>
	{
		bool TryGetHandler(out THandler handler);
	}
}
