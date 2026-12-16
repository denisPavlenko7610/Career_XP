using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CareerXP.Infrastructure.Content
{
	public sealed class AddressablesTextSource : ICatalogTextSource
	{
		public async Task<string> ReadTextAsync(string path)
		{
			AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(path);

			try
			{
				TextAsset asset = await handle.Task;

				if (handle.Status != AsyncOperationStatus.Succeeded || asset == null)
				{
					throw new CatalogImportException(path, 0, "Addressables could not load the text asset", handle.OperationException);
				}

				return asset.text;
			}
			finally
			{
				if (handle.IsValid())
				{
					Addressables.Release(handle);
				}
			}
		}
	}
}
