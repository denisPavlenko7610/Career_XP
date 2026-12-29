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
			builder.Register<SessionWorldMarketProvider>(Lifetime.Scoped);
			builder.RegisterFactory<GameSessionProjectionQueryService>(resolver =>
			{
				GameSession session = resolver.Resolve<GameSession>();
				ClassicCatalogProvider catalogProvider = resolver.Resolve<ClassicCatalogProvider>();
				SessionWorldMarketProvider marketProvider = resolver.Resolve<SessionWorldMarketProvider>();

				return new GameSessionProjectionQueryService(
					session,
					() => catalogProvider.IsLoaded ? catalogProvider.Catalog : null,
					marketProvider.GetMarket);
			}, Lifetime.Scoped);
			builder.Register<SessionActionCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionActionCommandHandlerProvider>();
			builder.Register<SessionGigWorkCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionGigWorkCommandHandlerProvider>();
			builder.Register<SessionPromotionCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionPromotionCommandHandlerProvider>();
			builder.Register<SessionPcEquipmentTradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionPcEquipmentTradeCommandHandlerProvider>();
			builder.Register<SessionSoftwarePurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionSoftwarePurchaseCommandHandlerProvider>();
			builder.Register<SessionGoodsPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionGoodsPurchaseCommandHandlerProvider>();
			builder.Register<SessionCoursePurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCoursePurchaseCommandHandlerProvider>();
			builder.Register<SessionCourseStudyCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCourseStudyCommandHandlerProvider>();
			builder.Register<SessionHousingChangeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionHousingChangeCommandHandlerProvider>();
			builder.Register<SessionHousingPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionHousingPurchaseCommandHandlerProvider>();
			builder.Register<SessionHousingSaleCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionHousingSaleCommandHandlerProvider>();
			builder.Register<SessionTransportTradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionTransportTradeCommandHandlerProvider>();
			builder.Register<SessionBusinessPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionBusinessPurchaseCommandHandlerProvider>();
			builder.Register<SessionBusinessUpgradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionBusinessUpgradeCommandHandlerProvider>();
			builder.Register<SessionBusinessIncomeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionBusinessIncomeCommandHandlerProvider>();
			builder.Register<SessionCorporationCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCorporationCommandHandlerProvider>();
			builder.Register<SessionTournamentPlayCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionTournamentPlayCommandHandlerProvider>();
			builder.Register<SessionBankTransferCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionBankTransferCommandHandlerProvider>();
			builder.Register<SessionAdRewardCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionAdRewardCommandHandlerProvider>();
			builder.Register<SessionWorldChoiceCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionWorldChoiceCommandHandlerProvider>();
			builder.Register<RewardedAdService>(Lifetime.Scoped);
			builder.Register<GameSessionSavePortAdapter>(Lifetime.Scoped).As<IGameSessionSavePort>();
			builder.Register<AutoSaveCommandService>(Lifetime.Scoped);
			builder.RegisterFactory<NotificationCenter>(resolver => new NotificationCenter(), Lifetime.Scoped);
			builder.Register<ActionCommandFeedbackService>(Lifetime.Scoped);
			builder.Register<ActivityRunner>(Lifetime.Scoped);
			builder.Register<SessionActivityGate>(Lifetime.Scoped);
			builder.Register<SessionCommandRunner>(Lifetime.Scoped);
			builder.Register<SessionActivityCommandController>(Lifetime.Scoped);
			builder.Register<SessionTradeCommandController>(Lifetime.Scoped);
			builder.Register<BusinessIncomeTicker>(Lifetime.Scoped);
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
