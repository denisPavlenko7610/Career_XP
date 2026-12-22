namespace CareerXP
{
	public interface IGameSessionTransportTradeCommandHandlerProvider
	{
		bool TryGetHandler(out TransportTradeCommandHandler handler);
	}
}