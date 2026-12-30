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
			builder.Register<SessionActionCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<ActionCommandHandler>>();
			builder.Register<SessionGigWorkCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<GigWorkCommandHandler>>();
			builder.Register<SessionPromotionCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<PromotionCommandHandler>>();
			builder.Register<SessionPcEquipmentTradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<PcEquipmentTradeCommandHandler>>();
			builder.Register<SessionSoftwarePurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<SoftwarePurchaseCommandHandler>>();
			builder.Register<SessionGoodsPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<GoodsPurchaseCommandHandler>>();
			builder.Register<SessionCoursePurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler>>();
			builder.Register<SessionCourseStudyCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<CourseStudyCommandHandler>>();
			builder.Register<SessionHousingChangeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<HousingChangeCommandHandler>>();
			builder.Register<SessionHousingPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler>>();
			builder.Register<SessionHousingSaleCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<HousingSaleCommandHandler>>();
			builder.Register<SessionTransportTradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<TransportTradeCommandHandler>>();
			builder.Register<SessionBusinessPurchaseCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler>>();
			builder.Register<SessionBusinessUpgradeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler>>();
			builder.Register<SessionBusinessIncomeCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<BusinessIncomeCommandHandler>>();
			builder.Register<SessionCorporationCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<OpenCorporationCommandHandler>>();
			builder.Register<SessionTournamentPlayCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler>>();
			builder.Register<SessionBankTransferCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<BankTransferCommandHandler>>();
			builder.Register<SessionAdRewardCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<AdRewardCommandHandler>>();
			builder.Register<SessionWorldChoiceCommandHandlerProvider>(Lifetime.Scoped).As<IGameSessionCommandHandlerProvider<WorldChoiceCommandHandler>>();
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
