using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using CareerXP.Presentation;
using RD.DependencyInjection;
using RD.Notifications;

namespace CareerXP.Bootstrap
{
	public static class SessionInstaller
	{
		public static void Install(ContainerBuilder builder)
		{
			builder.Register<GameSession>(Lifetime.Scoped);
			builder.Register<GameSessionSnapshotQueryService>(Lifetime.Scoped);
			builder.RegisterFactory<GameSessionProjectionQueryService>(resolver =>
			{
				GameSession session = resolver.Resolve<GameSession>();
				ClassicCatalogProvider catalogProvider = resolver.Resolve<ClassicCatalogProvider>();

				return new GameSessionProjectionQueryService(
					session,
					() => catalogProvider.IsLoaded ? catalogProvider.Catalog.Actions : null);
			}, Lifetime.Scoped);
			builder.Register<SessionActionCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionActionCommandHandlerProvider>();
			builder.Register<GameSessionSavePortAdapter>(Lifetime.Scoped).As<IGameSessionSavePort>();
			builder.Register<AutoSaveCommandService>(Lifetime.Scoped);
			builder.RegisterFactory<NotificationCenter>(resolver => new NotificationCenter(), Lifetime.Scoped);
			builder.Register<ActionCommandFeedbackService>(Lifetime.Scoped);
			builder.Register<GameSessionLifecycleService>(Lifetime.Scoped);
			builder.Register<ScreenNavigatorFactory>(Lifetime.Singleton).As<IScreenNavigatorFactory>();
		}

		public static void Install(ContainerBuilder builder, UiProbeScreen uiProbeScreen)
		{
			Install(builder, uiProbeScreen, null);
		}

		public static void Install(ContainerBuilder builder, UiProbeScreen uiProbeScreen, SessionShellScreen sessionShellScreen)
		{
			Install(builder);

			if (uiProbeScreen != null)
			{
				builder.RegisterComponent(uiProbeScreen);
			}

			if (sessionShellScreen != null)
			{
				builder.RegisterComponent(sessionShellScreen);
			}
		}
	}
}
