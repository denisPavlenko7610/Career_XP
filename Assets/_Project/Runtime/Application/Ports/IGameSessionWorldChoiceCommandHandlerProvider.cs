namespace CareerXP
{
	public interface IGameSessionWorldChoiceCommandHandlerProvider
	{
		bool TryGetHandler(out WorldChoiceCommandHandler handler);
	}
}
