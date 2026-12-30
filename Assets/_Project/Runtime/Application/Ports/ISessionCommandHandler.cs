namespace CareerXP
{
	public interface ISessionCommandHandler<in TCommand>
	{
		GameState State { get; }

		CommandResult Handle(TCommand command);
	}
}
