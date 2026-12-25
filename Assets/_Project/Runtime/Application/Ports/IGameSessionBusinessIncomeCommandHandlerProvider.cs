namespace CareerXP
{
	public interface IGameSessionBusinessIncomeCommandHandlerProvider
	{
		bool TryGetHandler(out BusinessIncomeCommandHandler handler);
	}
}