using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace CareerXP.Bootstrap
{
	public sealed class ApplicationLifetimeScope : LifetimeScope
	{
		[SerializeField]
		private TextAsset _uiStrings;

		protected override void Awake()
		{
			DontDestroyOnLoad(gameObject);

			base.Awake();
		}

		protected override void Configure(IContainerBuilder builder)
		{
			if (_uiStrings == null)
			{
				throw new InvalidOperationException("ApplicationLifetimeScope needs the UIStrings.csv asset");
			}

			ApplicationInstaller.Install(builder);
			LocalizationInstaller.Install(builder, _uiStrings.text);
		}
	}
}
