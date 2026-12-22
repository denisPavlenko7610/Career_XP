namespace CareerXP
{
	public interface IGameSessionCorporationCommandHandlerProvider
	{
		bool TryGetHandler(out OpenCorporationCommandHandler handler);
	}
}