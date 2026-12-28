using System.Collections;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CareerXP.Tests
{
	public sealed class AddressablesTextSourceTests
	{
		private const float TimeoutSeconds = 30f;
		private const string MissingPath = "Balance/Missing.csv";

		[UnityTest]
		public IEnumerator ReadTextAsync_ExistingAddress_ReturnsAssetText()
		{
			AddressablesTextSource source = new AddressablesTextSource();

			Task<string> read = source.ReadTextAsync(StartingConfigLoader.BalancePath);

			yield return WaitFor(read);

			Assert.IsFalse(read.IsFaulted, "Reading an existing address should succeed");
			StringAssert.Contains("startMoneyMinor", read.Result, "The balance table should be returned as text");
		}

		[UnityTest]
		public IEnumerator ReadTextAsync_MissingAddress_ThrowsCatalogImportException()
		{
			AddressablesTextSource source = new AddressablesTextSource();
			bool ignoredFailingMessages = LogAssert.ignoreFailingMessages;
			LogAssert.ignoreFailingMessages = true;

			try
			{
				Task<string> read = source.ReadTextAsync(MissingPath);

				yield return WaitFor(read);

				Assert.IsTrue(read.IsFaulted, "Reading a missing address should fail");
				Assert.IsInstanceOf<CatalogImportException>(read.Exception.InnerException, "The failure should be reported as a catalog import error");
				Assert.AreEqual(MissingPath, ((CatalogImportException)read.Exception.InnerException).Table, "The error should name the requested path");
			}
			finally
			{
				LogAssert.ignoreFailingMessages = ignoredFailingMessages;
			}
		}

		private static IEnumerator WaitFor(Task task)
		{
			float deadline = Time.realtimeSinceStartup + TimeoutSeconds;

			while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsTrue(task.IsCompleted, "Addressables did not complete the read in time");
		}
	}
}
