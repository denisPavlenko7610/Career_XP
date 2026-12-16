using System;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;
using VContainer;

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

		private static IObjectResolver BuildApplication()
		{
			ContainerBuilder builder = new ContainerBuilder();
			ApplicationInstaller.Install(builder);

			return builder.Build();
		}

		private static IScopedObjectResolver BuildSession(IObjectResolver application)
		{
			return application.CreateScope(SessionInstaller.Install);
		}

		[Test]
		public void ApplicationScope_Ports_ReportUnavailable()
		{
			using (IObjectResolver application = BuildApplication())
			{
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IAdvertisingPort>().Status);
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IPurchasePort>().Status);
				Assert.AreEqual(PortStatus.Unavailable, application.Resolve<IAnalyticsPort>().Status);
			}
		}

		[Test]
		public void ApplicationScope_Ports_AreSingletons()
		{
			using (IObjectResolver application = BuildApplication())
			{
				Assert.AreSame(application.Resolve<IAdvertisingPort>(), application.Resolve<IAdvertisingPort>());
			}
		}

		[Test]
		public void SessionScope_ResolvedTwice_ReturnsOneSession()
		{
			using (IObjectResolver application = BuildApplication())
			using (IScopedObjectResolver session = BuildSession(application))
			{
				Assert.AreSame(session.Resolve<GameSession>(), session.Resolve<GameSession>(), "A scope must hold exactly one session");
			}
		}

		[Test]
		public void ApplicationScope_CatalogProvider_IsSingletonAndNotLoadedUntilStarted()
		{
			using (IObjectResolver application = BuildApplication())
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
			using (IObjectResolver application = BuildApplication())
			using (IScopedObjectResolver session = BuildSession(application))
			{
				Assert.AreSame(application.Resolve<IAnalyticsPort>(), session.Resolve<IAnalyticsPort>());
			}
		}

		[Test]
		public void SessionScope_Disposed_DisposesSessionAndReleasesSubscriptions()
		{
			using (IObjectResolver application = BuildApplication())
			{
				IScopedObjectResolver scope = BuildSession(application);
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
			using (IObjectResolver application = BuildApplication())
			{
				IScopedObjectResolver first = BuildSession(application);
				GameSession firstSession = first.Resolve<GameSession>();
				CountingSubscription subscription = new CountingSubscription();
				firstSession.Track(subscription);
				first.Dispose();

				using (IScopedObjectResolver second = BuildSession(application))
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
			using (IObjectResolver application = BuildApplication())
			using (IScopedObjectResolver first = BuildSession(application))
			using (IScopedObjectResolver second = BuildSession(application))
			{
				Assert.AreNotSame(first.Resolve<GameSession>(), second.Resolve<GameSession>());
			}
		}
	}
}
