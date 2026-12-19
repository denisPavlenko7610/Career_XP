namespace CareerXP
{
	public interface IGameSessionTournamentPlayCommandHandlerProvider
	{
		bool TryGetHandler(out TournamentPlayCommandHandler handler);
	}
}