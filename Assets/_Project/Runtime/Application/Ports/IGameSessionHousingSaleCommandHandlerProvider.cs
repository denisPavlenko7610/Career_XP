namespace CareerXP
{
	public interface IGameSessionHousingSaleCommandHandlerProvider
	{
		bool TryGetHandler(out HousingSaleCommandHandler handler);
	}
}