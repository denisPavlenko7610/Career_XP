using System.Threading;
using CareerXP.Infrastructure.Content;
using RD.Startup;
using UnityEngine;

namespace CareerXP.Bootstrap
{
	public sealed class CatalogLoadingEntryPoint : StartupStep
	{
		private readonly ClassicCatalogProvider _provider;

		public CatalogLoadingEntryPoint(ClassicCatalogProvider provider)
			: base("catalog")
		{
			_provider = provider;
		}

		public override async Awaitable StartAsync(CancellationToken cancellationToken = default)
		{
			await _provider.LoadAsync();
		}
	}
}
