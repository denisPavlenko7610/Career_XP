using System;
using RD.DependencyInjection;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public sealed class ApplicationLifetimeScope : LifetimeScope
	{
		private static ApplicationLifetimeScope _current;

		[SerializeField]
		private TextAsset _uiStrings;

		[SerializeField]
		private TextAsset _contentStrings;

		public static ApplicationLifetimeScope Current => _current;

		protected override void Awake()
		{
			if (_current != null && _current != this)
			{
				Destroy(gameObject);

				return;
			}

			_current = this;
			DontDestroyOnLoad(gameObject);

			base.Awake();
		}

		protected override void OnDestroy()
		{
			if (_current == this)
			{
				_current = null;
			}

			base.OnDestroy();
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Reset()
		{
			_current = null;
		}

		protected override void Configure(ContainerBuilder builder)
		{
			if (_uiStrings == null)
			{
				throw new InvalidOperationException("ApplicationLifetimeScope needs the UIStrings.csv asset");
			}

			ApplicationInstaller.Install(builder);
			LocalizationInstaller.Install(builder, _uiStrings.text, _contentStrings == null ? null : _contentStrings.text);
		}
	}
}
