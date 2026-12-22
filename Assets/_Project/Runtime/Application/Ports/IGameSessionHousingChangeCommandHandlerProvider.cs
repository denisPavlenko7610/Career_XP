namespace CareerXP
{
	public interface IGameSessionHousingChangeCommandHandlerProvider
	{
		bool TryGetHandler(out HousingChangeCommandHandler handler);
	}
}