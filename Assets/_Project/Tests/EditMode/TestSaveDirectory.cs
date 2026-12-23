using System;
using System.IO;
using CareerXP.Bootstrap;
using CareerXP.Tests;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine.TestTools;

[assembly: PrebuildSetupWithTestData(typeof(TestSaveDirectory))]

namespace CareerXP.Tests
{
	public sealed class TestSaveDirectory : IPrebuildSetupWithTestData, IErrorCallbacks
	{
		[InitializeOnLoadMethod]
		private static void Register()
		{
			TestRunnerApi.RegisterTestCallback(new TestSaveDirectory());
		}

		public void Setup(TestData testData)
		{
			string directory = Path.Combine(Path.GetTempPath(), "CareerXP.Tests.Saves");

			if (Directory.Exists(directory))
			{
				Directory.Delete(directory, true);
			}

			Directory.CreateDirectory(directory);
			Environment.SetEnvironmentVariable(ApplicationInstaller.SaveDirectoryVariable, directory);
		}

		public void RunStarted(ITestAdaptor testsToRun)
		{
		}

		public void RunFinished(ITestResultAdaptor result)
		{
			RestoreDefaultDirectory();
		}

		public void TestStarted(ITestAdaptor test)
		{
		}

		public void TestFinished(ITestResultAdaptor result)
		{
		}

		public void OnError(string message)
		{
			RestoreDefaultDirectory();
		}

		private static void RestoreDefaultDirectory()
		{
			Environment.SetEnvironmentVariable(ApplicationInstaller.SaveDirectoryVariable, null);
		}
	}
}
