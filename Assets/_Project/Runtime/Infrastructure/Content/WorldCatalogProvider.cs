using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerXP.Infrastructure.Content
{
	public sealed class WorldCatalogProvider
	{
		private readonly ICatalogTextSource _source;
		private WorldCatalog _catalog;

		public WorldCatalogProvider(ICatalogTextSource source)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public bool IsLoaded
		{
			get { return _catalog != null; }
		}

		public WorldCatalog Catalog
		{
			get { return _catalog ?? throw new InvalidOperationException("The world catalog is not loaded yet"); }
		}

		public async Task LoadAsync()
		{
			if (_catalog != null)
			{
				return;
			}

			Dictionary<string, string> texts = new Dictionary<string, string>();

			foreach (string path in WorldCatalogLoader.Paths)
			{
				texts[path] = await _source.ReadTextAsync(path);
			}

			_catalog = new WorldCatalogLoader(path => texts[path]).Load();
		}
	}
}
