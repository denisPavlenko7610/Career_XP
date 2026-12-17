using System;
using System.Collections;
using CareerXP.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using RD.DependencyInjection;

namespace CareerXP.Tests
{
	public sealed class MainSceneSessionTests
	{
		private const string MainScene = "Main";

		private sealed class CountingSubscription : IDisposable
		{
			public int ReleaseCount { get; private set; }

			public void Dispose()
			{
				ReleaseCount++;
			}
		}

		private static SessionLifetimeScope[] FindScopes()
		{
			return UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>();
		}

		[UnityTest]
		public IEnumerator MainScene_Loaded_CreatesOneSessionWithApplicationPorts()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);

			SessionLifetimeScope[] scopes = FindScopes();

			Assert.AreEqual(1, scopes.Length, "Main scene must hold exactly one session scope");

			GameSession session = scopes[0].Container.Resolve<GameSession>();

			Assert.IsFalse(session.IsDisposed);
			Assert.AreEqual(PortStatus.Unavailable, scopes[0].Container.Resolve<IAdvertisingPort>().Status);
		}

		[UnityTest]
		public IEnumerator MainScene_Reloaded_ReleasesOldSubscriptionsAndStartsOneFreshSession()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);

			GameSession first = FindScopes()[0].Container.Resolve<GameSession>();
			CountingSubscription subscription = new CountingSubscription();
			first.Track(subscription);

			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);

			SessionLifetimeScope[] scopes = FindScopes();

			Assert.AreEqual(1, scopes.Length, "A reload must not leave a second session scope");

			GameSession second = scopes[0].Container.Resolve<GameSession>();

			Assert.AreNotSame(first, second);
			Assert.IsTrue(first.IsDisposed, "The old session must be disposed on reload");
			Assert.AreEqual(1, subscription.ReleaseCount, "The old subscription must be released exactly once");
			Assert.AreEqual(0, second.SubscriptionCount, "The new session must start without subscriptions");
		}
	}
}
