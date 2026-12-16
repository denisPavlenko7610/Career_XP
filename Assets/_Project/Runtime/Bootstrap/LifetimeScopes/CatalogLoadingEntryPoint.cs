using System.Threading;
using CareerXP.Infrastructure.Content;
using UnityEngine;
using VContainer.Unity;

namespace CareerXP.Bootstrap
{
	public sealed class CatalogLoadingEntryPoint : IAsyncStartable
	{
		private readonly ClassicCatalogProvider _provider;

		public CatalogLoadingEntryPoint(ClassicCatalogProvider provider)
		{
			_provider = provider;
		}

		public async Awaitable StartAsync(CancellationToken cancellation = default)
		{
			await _provider.LoadAsync();
		}
	}
}
