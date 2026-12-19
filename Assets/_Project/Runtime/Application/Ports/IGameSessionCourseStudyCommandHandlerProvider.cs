namespace CareerXP
{
	public interface IGameSessionCourseStudyCommandHandlerProvider
	{
		bool TryGetHandler(out CourseStudyCommandHandler handler);
	}
}