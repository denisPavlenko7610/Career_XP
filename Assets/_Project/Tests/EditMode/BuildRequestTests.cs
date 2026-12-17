using System.Text.RegularExpressions;
using CareerXP.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CareerXP.Tests
{
	public sealed class BuildRequestTests
	{
		[Test]
		public void TryParse_TargetAndOutput_ReturnsRequest()
		{
			string[] args = { "Unity.exe", "-buildTarget", "WebGL", "-buildOutput", "Builds/Web" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsTrue(parsed, error);
			Assert.AreEqual(BuildTarget.WebGL, request.Target);
			Assert.AreEqual("Builds/Web", request.OutputPath);
			Assert.IsFalse(request.Development);
		}

		[Test]
		public void TryParse_TargetIsCaseInsensitive_ReturnsRequest()
		{
			string[] args = { "-BUILDTARGET", "standalonewindows64", "-buildoutput", "Builds/Win/Game.exe" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsTrue(parsed, error);
			Assert.AreEqual(BuildTarget.StandaloneWindows64, request.Target);
		}

		[Test]
		public void TryParse_DevelopmentFlag_SetsDevelopment()
		{
			string[] args = { "-buildTarget", "Android", "-buildOutput", "Builds/App.apk", "-developmentBuild" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsTrue(parsed, error);
			Assert.IsTrue(request.Development);
		}

		[Test]
		public void TryParse_MissingTarget_ReturnsError()
		{
			string[] args = { "-buildOutput", "Builds/Web" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsFalse(parsed);
			Assert.IsNull(request);
			Assert.IsNotEmpty(error);
		}

		[Test]
		public void TryParse_MissingOutput_ReturnsError()
		{
			string[] args = { "-buildTarget", "WebGL" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsFalse(parsed);
			Assert.IsNull(request);
			Assert.IsNotEmpty(error);
		}

		[TestCase("NotATarget")]
		[TestCase("12345")]
		[TestCase("")]
		public void TryParse_UnknownTarget_ReturnsError(string target)
		{
			string[] args = { "-buildTarget", target, "-buildOutput", "Builds/X" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsFalse(parsed);
			Assert.IsNull(request);
			Assert.IsNotEmpty(error);
		}

		[Test]
		public void TryParse_ValueMissingAfterFlag_ReturnsError()
		{
			string[] args = { "-buildOutput", "Builds/X", "-buildTarget" };

			bool parsed = BuildRequest.TryParse(args, out BuildRequest request, out string error);

			Assert.IsFalse(parsed);
			Assert.IsNull(request);
			Assert.IsNotEmpty(error);
		}

		[Test]
		public void Run_NoArguments_ReturnsBadArgumentsCode()
		{
			LogAssert.Expect(LogType.Error, new Regex("Missing"));

			int code = BuildCommand.Run(new string[0]);

			Assert.AreEqual(BuildCommand.ExitBadArguments, code);
		}

		[Test]
		public void Run_TargetDiffersFromActive_ReturnsWrongTargetCode()
		{
			BuildTarget other = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? BuildTarget.WebGL : BuildTarget.Android;
			string[] args = { "-buildTarget", other.ToString(), "-buildOutput", "Builds/Never" };

			LogAssert.Expect(LogType.Error, new Regex("Active build target"));

			int code = BuildCommand.Run(args);

			Assert.AreEqual(BuildCommand.ExitWrongTarget, code);
		}

		[Test]
		public void BuildSettings_MainSceneIsFirst_UsesGameEntryPoint()
		{
			EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

			Assert.IsNotEmpty(scenes);
			Assert.AreEqual("Assets/_Project/Scenes/Main.unity", scenes[0].path);
		}
	}
}
