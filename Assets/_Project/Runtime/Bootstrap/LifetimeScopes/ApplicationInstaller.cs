using CareerXP.Infrastructure.Advertising;
using CareerXP.Infrastructure.Analytics;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Persistence;
using CareerXP.Infrastructure.Purchases;
using RD.DependencyInjection;
using RD.Foundation;
using RD.Settings;
using RD.Startup;

namespace CareerXP.Bootstrap
{
	public static class ApplicationInstaller
	{
		public static void Install(ContainerBuilder builder)
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			builder.Register<AdMobAdvertising>(Lifetime.Singleton).As<IAdvertisingPort>();
#else
			builder.Register<UnavailableAdvertising>(Lifetime.Singleton).As<IAdvertisingPort>();
#endif
			builder.Register<UnavailablePurchases>(Lifetime.Singleton).As<IPurchasePort>();
			builder.Register<UnavailableAnalytics>(Lifetime.Singleton).As<IAnalyticsPort>();
			builder.RegisterInstance<ISettingsService>(
				new SettingsService(new PlayerPrefsKeyValueStore("CareerXP.")));

			builder.Register<AddressablesTextSource>(Lifetime.Singleton).As<ICatalogTextSource>();
#if UNITY_WEBGL && !UNITY_EDITOR
			builder.Register<WebBrowserSaveStorage>(Lifetime.Singleton).As<IWebSaveStorage>();
			builder.Register<WebSavePort>(Lifetime.Singleton).As<ISavePort<SaveData>>();
#else
			builder.RegisterInstance<ISavePort<SaveData>>(new FileSavePort(UnityEngine.Application.persistentDataPath));
#endif
			builder.Register<ClassicGameSessionFactory>(Lifetime.Singleton).As<IGameSessionFactory>();
			builder.Register<ClassicCatalogProvider>(Lifetime.Singleton);
			builder.Register<CatalogLoadingEntryPoint>(Lifetime.Singleton);
			builder.RegisterFactory<StartupPipeline>(resolver => new StartupPipeline(
				new IStartupStep[] { resolver.Resolve<CatalogLoadingEntryPoint>() }
			), Lifetime.Singleton);
			builder.RegisterEntryPoint<ApplicationStartupEntryPoint>();
		}
	}
}
