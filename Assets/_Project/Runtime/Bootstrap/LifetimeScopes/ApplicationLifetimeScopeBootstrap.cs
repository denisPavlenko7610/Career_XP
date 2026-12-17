using System;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public static class ApplicationLifetimeScopeBootstrap
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Install()
		{
			if (ApplicationLifetimeScope.Current != null)
			{
				return;
			}

			GameObject prefab = Resources.Load<GameObject>("ApplicationLifetimeScope");
			if (prefab == null)
			{
				throw new InvalidOperationException("Application lifetime scope prefab was not found in Resources.");
			}

			UnityEngine.Object.Instantiate(prefab);
		}
	}
}