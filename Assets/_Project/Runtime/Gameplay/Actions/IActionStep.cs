namespace CareerXP
{
	public interface IActionStep
	{
		void Apply(GameState state, ActionDefinition action);
	}
}
