namespace CareerXP
{
	public interface IGameSessionCoursePurchaseCommandHandlerProvider
	{
		bool TryGetHandler(out CoursePurchaseCommandHandler handler);
	}
}