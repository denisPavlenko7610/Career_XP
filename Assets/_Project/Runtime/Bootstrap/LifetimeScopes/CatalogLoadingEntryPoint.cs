using System.Threading;
using CareerXP.Infrastructure.Content;
using RD.Startup;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public sealed class CatalogLoadingEntryPoint : StartupStep
	{
		private readonly ClassicCatalogProvider _provider;
		private readonly WorldCatalogProvider _worldProvider;

		public CatalogLoadingEntryPoint(ClassicCatalogProvider provider, WorldCatalogProvider worldProvider)
			: base("catalog")
		{
			_provider = provider;
			_worldProvider = worldProvider;
		}

		public override async Awaitable StartAsync(CancellationToken cancellationToken = default)
		{
			await _provider.LoadAsync();
			await _worldProvider.LoadAsync();
		}
	}
}
