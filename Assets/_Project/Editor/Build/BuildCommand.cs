using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Editor.Content;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CareerXP.Editor.Build
{
	public static class BuildCommand
	{
		public const int ExitOk = 0;
		public const int ExitBuildFailed = 1;
		public const int ExitBadArguments = 2;
		public const int ExitWrongTarget = 3;
		public const int ExitNoScenes = 4;
		public const int ExitContentFailed = 5;
		public const int ExitContentInvalid = 10;

		public const string ErrorLogPath = "Logs/BuildErrors.txt";

		public static void Build()
		{
			int code = Run(Environment.GetCommandLineArgs());

			EditorApplication.Exit(code);
		}

		public static int Run(IReadOnlyList<string> args)
		{
			if (File.Exists(ErrorLogPath))
			{
				File.Delete(ErrorLogPath);
			}

			if (!BuildRequest.TryParse(args, out BuildRequest request, out string error))
			{
				return Fail(ExitBadArguments, error);
			}

			if (EditorUserBuildSettings.activeBuildTarget != request.Target)
			{
				return Fail(ExitWrongTarget, "Active build target is " + EditorUserBuildSettings.activeBuildTarget + ", requested " + request.Target + ". Start the Editor with -buildTarget " + request.Target + ".");
			}

			string[] scenes = EnabledScenes();

			if (scenes.Length == 0)
			{
				return Fail(ExitNoScenes, "No enabled scenes in Build Settings.");
			}

			IReadOnlyList<ContentIssue> issues = ContentValidationCommand.Run(false);

			if (issues.Count > 0)
			{
				return Fail(ExitContentInvalid, ContentValidationCommand.Describe(issues));
			}

			GameDataAddressables.Sync();
			AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult content);

			if (!string.IsNullOrEmpty(content.Error))
			{
				return Fail(ExitContentFailed, "Addressables build failed: " + content.Error);
			}

			BuildPlayerOptions options = new BuildPlayerOptions
			{
				scenes = scenes,
				locationPathName = request.OutputPath,
				target = request.Target,
				options = request.Development ? BuildOptions.Development : BuildOptions.None
			};

			BuildReport report = BuildPipeline.BuildPlayer(options);

			if (report.summary.result != BuildResult.Succeeded)
			{
				return Fail(ExitBuildFailed, DescribeFailure(report));
			}

			Debug.Log("Build succeeded: " + request.Target + " -> " + request.OutputPath + ", " + report.summary.totalSize + " bytes.");

			return ExitOk;
		}

		private static string[] EnabledScenes()
		{
			List<string> scenes = new List<string>();

			foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
			{
				if (scene.enabled)
				{
					scenes.Add(scene.path);
				}
			}

			return scenes.ToArray();
		}

		private static string DescribeFailure(BuildReport report)
		{
			StringBuilder builder = new StringBuilder();

			builder.Append("Build ").Append(report.summary.result).Append(" with ").Append(report.summary.totalErrors).Append(" errors.");

			foreach (BuildStep step in report.steps)
			{
				foreach (BuildStepMessage message in step.messages)
				{
					if (message.type == LogType.Error || message.type == LogType.Exception)
					{
						builder.AppendLine().Append(message.content);
					}
				}
			}

			return builder.ToString();
		}

		private static int Fail(int code, string message)
		{
			Debug.LogError(message);

			string directory = Path.GetDirectoryName(ErrorLogPath);

			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}

			File.WriteAllText(ErrorLogPath, "exit " + code + Environment.NewLine + message + Environment.NewLine);

			return code;
		}
	}
}
