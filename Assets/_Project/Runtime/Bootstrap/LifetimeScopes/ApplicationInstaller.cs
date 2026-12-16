using CareerXP.Infrastructure.Advertising;
using CareerXP.Infrastructure.Analytics;
using CareerXP.Infrastructure.Content;
using CareerXP.Infrastructure.Purchases;
using VContainer;
using VContainer.Unity;

namespace CareerXP.Bootstrap
{
	public static class ApplicationInstaller
	{
		public static void Install(IContainerBuilder builder)
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			builder.Register<AdMobAdvertising>(Lifetime.Singleton).As<IAdvertisingPort>();
#else
			builder.Register<UnavailableAdvertising>(Lifetime.Singleton).As<IAdvertisingPort>();
#endif
			builder.Register<UnavailablePurchases>(Lifetime.Singleton).As<IPurchasePort>();
			builder.Register<UnavailableAnalytics>(Lifetime.Singleton).As<IAnalyticsPort>();

			builder.Register<AddressablesTextSource>(Lifetime.Singleton).As<ICatalogTextSource>();
			builder.Register<ClassicCatalogProvider>(Lifetime.Singleton);
			builder.RegisterEntryPoint<CatalogLoadingEntryPoint>();
		}
	}
}
