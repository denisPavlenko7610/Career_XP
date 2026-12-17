using System;
using CareerXP.Presentation;
using RD.DependencyInjection;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public sealed class SessionLifetimeScope : LifetimeScope
	{
		[SerializeField]
		private UiProbeScreen _uiProbeScreen;
		[SerializeField]
		private SessionShellScreen _sessionShellScreen;

		protected override void Awake()
		{
			ApplicationLifetimeScope parent = ApplicationLifetimeScope.Current;
			if (parent == null)
			{
				throw new InvalidOperationException("Application lifetime scope must be built before a session scope.");
			}

			Build(parent);
			base.Awake();
		}

		protected override void Configure(ContainerBuilder builder)
		{
			SessionInstaller.Install(builder, _uiProbeScreen, _sessionShellScreen);
		}
	}
}
