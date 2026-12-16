using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CareerXP.Infrastructure.Content
{
	public sealed class ClassicCatalogProvider
	{
		private readonly ICatalogTextSource _source;

		private ClassicCatalog _catalog;

		public ClassicCatalogProvider(ICatalogTextSource source)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public bool IsLoaded
		{
			get { return _catalog != null; }
		}

		public ClassicCatalog Catalog
		{
			get
			{
				if (_catalog == null)
				{
					throw new InvalidOperationException("The classic catalog is not loaded yet");
				}

				return _catalog;
			}
		}

		public async Task LoadAsync()
		{
			if (_catalog != null)
			{
				return;
			}

			Dictionary<string, string> texts = new Dictionary<string, string>();

			foreach (string path in ClassicCatalogLoader.Paths)
			{
				texts[path] = await _source.ReadTextAsync(path);
			}

			ClassicCatalogLoader loader = new ClassicCatalogLoader(path => texts[path]);

			_catalog = loader.Load();
		}
	}
}
