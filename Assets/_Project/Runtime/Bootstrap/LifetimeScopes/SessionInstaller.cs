using VContainer;

namespace CareerXP.Bootstrap
{
	public static class SessionInstaller
	{
		public static void Install(IContainerBuilder builder)
		{
			builder.Register<GameSession>(Lifetime.Scoped);
		}
	}
}
