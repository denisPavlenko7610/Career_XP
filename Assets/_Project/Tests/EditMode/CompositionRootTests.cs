using System;
using System.IO;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;
using RD.DependencyInjection;

namespace CareerXP.Tests
{
	public sealed class CompositionRootTests
	{
		private sealed class CountingSubscription : IDisposable
		{
			public int ReleaseCount { get; private set; }

			public void Dispose()
			{
				ReleaseCount++;
			}
		}

		private static Container BuildApplication()
		{
			ContainerBuilder builder = new ContainerBuilder();
			ApplicationInstaller.Install(builder);

			string uiStringsPath = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Localization", "UIStrings.csv");
			LocalizationInstaller.Install(builder, File.ReadAllText(uiStringsPath));

			return builder.Build();
		}

		private static Container BuildSession(Container application)
		{
			return application.CreateScope(SessionInstaller.Install);
		}

		[Test]
		public void ApplicationScope_Ports_ReportUnavailable()
		{
			using (Container application = BuildApplication())
			{
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IAdvertisingPort>().Status);
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IPurchasePort>().Status);
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IAnalyticsPort>().Status);
			}
		}

		[Test]
		public void ApplicationScope_Ports_AreSingletons()
		{
			using (Container application = BuildApplication())
			{
				Assert.AreSame(application.Resolve<IAdvertisingPort>(), application.Resolve<IAdvertisingPort>());
			}
		}

		[Test]
		public void SessionScope_ResolvedTwice_ReturnsOneSession()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				Assert.AreSame(session.Resolve<GameSession>(), session.Resolve<GameSession>(), "A scope must hold exactly one session");
			}
		}

		[Test]
		public void ApplicationScope_CatalogProvider_IsSingletonAndNotLoadedUntilStarted()
		{
			using (Container application = BuildApplication())
			{
				ClassicCatalogProvider provider = application.Resolve<ClassicCatalogProvider>();

				Assert.AreSame(provider, application.Resolve<ClassicCatalogProvider>());
				Assert.IsFalse(provider.IsLoaded);
				Assert.IsInstanceOf<AddressablesTextSource>(application.Resolve<ICatalogTextSource>());
			}
		}

		[Test]
		public void SessionScope_ResolvesApplicationPorts_FromParent()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				Assert.AreSame(application.Resolve<IAnalyticsPort>(), session.Resolve<IAnalyticsPort>());
			}
		}

		[Test]
		public void SessionScope_ResolvesGigWorkHandlerProvider()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<GigWorkCommandHandler> provider = session.Resolve<IGameSessionCommandHandlerProvider<GigWorkCommandHandler>>();

				Assert.IsNotNull(provider);
				Assert.IsFalse(provider.TryGetHandler(out GigWorkCommandHandler handler));
				Assert.IsNull(handler);
			}
		}

		[Test]
		public void SessionScope_ResolvesHousingSaleTransportTradeAndBusinessHandlerProviders()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<HousingSaleCommandHandler> housingProvider = session.Resolve<IGameSessionCommandHandlerProvider<HousingSaleCommandHandler>>();
				IGameSessionCommandHandlerProvider<TransportTradeCommandHandler> transportProvider = session.Resolve<IGameSessionCommandHandlerProvider<TransportTradeCommandHandler>>();
				IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler> businessProvider = session.Resolve<IGameSessionCommandHandlerProvider<BusinessPurchaseCommandHandler>>();
				IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler> businessUpgradeProvider = session.Resolve<IGameSessionCommandHandlerProvider<BusinessUpgradeCommandHandler>>();
				IGameSessionCommandHandlerProvider<OpenCorporationCommandHandler> corporationProvider = session.Resolve<IGameSessionCommandHandlerProvider<OpenCorporationCommandHandler>>();

				Assert.IsNotNull(housingProvider);
				Assert.IsNotNull(transportProvider);
				Assert.IsNotNull(businessProvider);
				Assert.IsNotNull(businessUpgradeProvider);
				Assert.IsNotNull(corporationProvider);
				Assert.IsFalse(housingProvider.TryGetHandler(out HousingSaleCommandHandler housingHandler));
				Assert.IsFalse(transportProvider.TryGetHandler(out TransportTradeCommandHandler transportHandler));
				Assert.IsFalse(businessProvider.TryGetHandler(out BusinessPurchaseCommandHandler businessHandler));
				Assert.IsFalse(businessUpgradeProvider.TryGetHandler(out BusinessUpgradeCommandHandler businessUpgradeHandler));
				Assert.IsFalse(corporationProvider.TryGetHandler(out OpenCorporationCommandHandler corporationHandler));
				Assert.IsNull(housingHandler);
				Assert.IsNull(transportHandler);
				Assert.IsNull(businessHandler);
				Assert.IsNull(businessUpgradeHandler);
				Assert.IsNull(corporationHandler);
			}
		}

		[Test]
		public void SessionScope_ResolvesCoursePurchaseHandlerProvider()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler> provider = session.Resolve<IGameSessionCommandHandlerProvider<CoursePurchaseCommandHandler>>();

				Assert.IsNotNull(provider);
				Assert.IsFalse(provider.TryGetHandler(out CoursePurchaseCommandHandler handler));
				Assert.IsNull(handler);
			}
		}

		[Test]
		public void SessionScope_ResolvesHousingPurchaseHandlerProvider()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler> provider = session.Resolve<IGameSessionCommandHandlerProvider<HousingPurchaseCommandHandler>>();

				Assert.IsNotNull(provider);
				Assert.IsFalse(provider.TryGetHandler(out HousingPurchaseCommandHandler handler));
				Assert.IsNull(handler);
			}
		}

		[Test]
		public void SessionScope_ResolvesBankTransferHandlerProvider()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<BankTransferCommandHandler> provider = session.Resolve<IGameSessionCommandHandlerProvider<BankTransferCommandHandler>>();

				Assert.IsNotNull(provider);
				Assert.IsFalse(provider.TryGetHandler(out BankTransferCommandHandler handler));
				Assert.IsNull(handler);
			}
		}

		[Test]
		public void SessionScope_ResolvesTournamentPlayHandlerProvider()
		{
			using (Container application = BuildApplication())
			using (Container session = BuildSession(application))
			{
				IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler> provider = session.Resolve<IGameSessionCommandHandlerProvider<TournamentPlayCommandHandler>>();

				Assert.IsNotNull(provider);
				Assert.IsFalse(provider.TryGetHandler(out TournamentPlayCommandHandler handler));
				Assert.IsNull(handler);
			}
		}

		[Test]
		public void SessionScope_Disposed_DisposesSessionAndReleasesSubscriptions()
		{
			using (Container application = BuildApplication())
			{
				Container scope = BuildSession(application);
				GameSession session = scope.Resolve<GameSession>();
				CountingSubscription subscription = new CountingSubscription();
				session.Track(subscription);

				scope.Dispose();

				Assert.IsTrue(session.IsDisposed, "Disposing the scope must dispose the session");
				Assert.AreEqual(1, subscription.ReleaseCount);
			}
		}

		[Test]
		public void SessionScope_RecreatedAfterDispose_StartsFreshSessionWithoutOldSubscriptions()
		{
			using (Container application = BuildApplication())
			{
				Container first = BuildSession(application);
				GameSession firstSession = first.Resolve<GameSession>();
				CountingSubscription subscription = new CountingSubscription();
				firstSession.Track(subscription);
				first.Dispose();

				using (Container second = BuildSession(application))
				{
					GameSession secondSession = second.Resolve<GameSession>();

					Assert.AreNotSame(firstSession, secondSession);
					Assert.IsFalse(secondSession.IsDisposed);
					Assert.AreEqual(0, secondSession.SubscriptionCount, "A new session must not inherit subscriptions");
					Assert.AreEqual(1, subscription.ReleaseCount, "The old subscription must be released exactly once");
				}
			}
		}

		[Test]
		public void SessionScope_TwoSimultaneousScopes_HoldIndependentSessions()
		{
			using (Container application = BuildApplication())
			using (Container first = BuildSession(application))
			using (Container second = BuildSession(application))
			{
				Assert.AreNotSame(first.Resolve<GameSession>(), second.Resolve<GameSession>());
			}
		}
	}
}
