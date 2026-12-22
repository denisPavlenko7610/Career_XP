using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class ClassicCatalogProviderTests
	{
		private sealed class DirectorySource : ICatalogTextSource
		{
			public List<string> Requested { get; } = new List<string>();

			public Task<string> ReadTextAsync(string path)
			{
				Requested.Add(path);

				string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData"));

				return Task.FromResult(File.ReadAllText(Path.Combine(root, path), Encoding.UTF8));
			}
		}

		private sealed class FailingSource : ICatalogTextSource
		{
			public Task<string> ReadTextAsync(string path)
			{
				throw new CatalogImportException(path, 0, "Addressables could not load the text asset");
			}
		}

		[Test]
		public void Catalog_BeforeLoad_Throws()
		{
			ClassicCatalogProvider provider = new ClassicCatalogProvider(new DirectorySource());

			Assert.IsFalse(provider.IsLoaded);
			Assert.Throws<InvalidOperationException>(() => { ClassicCatalog catalog = provider.Catalog; });
		}

		[Test]
		public void Constructor_NullSource_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => new ClassicCatalogProvider(null));
		}

		[Test]
		public void LoadAsync_GameData_BuildsCatalogFromEveryClassicTable()
		{
			DirectorySource source = new DirectorySource();
			ClassicCatalogProvider provider = new ClassicCatalogProvider(source);

			provider.LoadAsync().GetAwaiter().GetResult();

			Assert.IsTrue(provider.IsLoaded);
			CollectionAssert.AreEquivalent(ClassicCatalogLoader.Paths, source.Requested);
			Assert.Greater(provider.Catalog.Actions.All.Count, 0);
			Assert.Greater(provider.Catalog.Gigs.All.Count, 0);
			Assert.AreEqual(5, provider.Catalog.Presets.Count);
			Assert.AreEqual(10, provider.Catalog.Courses.Count);
			Assert.AreEqual(30, provider.Catalog.QuizQuestions.Count);
			Assert.AreEqual(3, provider.Catalog.Tournaments.Count);
			Assert.AreEqual(9, provider.Catalog.Businesses.Count);
		}

		[Test]
		public void LoadAsync_CalledTwice_ReadsEachTableOnce()
		{
			DirectorySource source = new DirectorySource();
			ClassicCatalogProvider provider = new ClassicCatalogProvider(source);

			provider.LoadAsync().GetAwaiter().GetResult();
			ClassicCatalog first = provider.Catalog;
			provider.LoadAsync().GetAwaiter().GetResult();

			Assert.AreSame(first, provider.Catalog);
			Assert.AreEqual(ClassicCatalogLoader.Paths.Length, source.Requested.Count);
		}

		[Test]
		public void LoadAsync_SourceFails_LeavesCatalogUnloadedAndRethrows()
		{
			ClassicCatalogProvider provider = new ClassicCatalogProvider(new FailingSource());

			Assert.Throws<CatalogImportException>(() => provider.LoadAsync().GetAwaiter().GetResult());
			Assert.IsFalse(provider.IsLoaded);
		}
	}
}
