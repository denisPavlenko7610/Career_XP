using System;
using System.IO;
using System.Linq;
using CareerXP.Editor.Content;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CareerXP.Editor.Build
{
	public static class GooglePlayBuild
	{
		private const string ApplicationIdentifier = "com.rd.careerxp";
		private const string KeystorePath = "Keystore/user.keystore";
		private const string KeyAlias = "key";
		private const string BundleName = "CareerXP";
		private const string ProbeScenePath = "Assets/_Project/Scenes/UiProbe.unity";
		private const string PasswordVariable = "CAREERXP_KEYSTORE_PASS";
		private const string PasswordKey = "CareerXP.Android.KeystorePass";
		private const string LastVersionCodeKey = "CareerXP.Android.LastBuiltVersionCode";

		[MenuItem("Career XP/Android/Build release AAB")]
		public static void BuildReleaseBundle()
		{
			CheckAdvertisingIds();
			ApplyReleaseSettings();
			ApplySigning();
			string[] scenes = EditorBuildSettings.scenes
				.Where(scene => scene.enabled && scene.path != ProbeScenePath)
				.Select(scene => scene.path)
				.ToArray();
			if (scenes.Length == 0)
			{
				throw new BuildFailedException("No enabled scenes in Build Settings.");
			}
			System.Collections.Generic.IReadOnlyList<ContentIssue> issues = ContentValidationCommand.Run(false);
			if (issues.Count > 0)
			{
				throw new BuildFailedException(ContentValidationCommand.Describe(issues));
			}

			GameDataAddressables.Sync();
			AddressableAssetSettings.BuildPlayerContent(out UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult content);
			if (!string.IsNullOrEmpty(content.Error))
			{
				throw new BuildFailedException("Addressables build failed: " + content.Error);
			}

			int versionCode = Math.Max(PlayerSettings.Android.bundleVersionCode, EditorPrefs.GetInt(LastVersionCodeKey, 0) + 1);
			PlayerSettings.Android.bundleVersionCode = versionCode;
			AssetDatabase.SaveAssets();

			string output = $"Builds/Android/{BundleName}-{PlayerSettings.bundleVersion}-{versionCode}.aab";
			Directory.CreateDirectory(Path.GetDirectoryName(output));
			bool buildAppBundle = EditorUserBuildSettings.buildAppBundle;
			bool development = EditorUserBuildSettings.development;
			BuildReport report;
			try
			{
				EditorUserBuildSettings.buildAppBundle = true;
				EditorUserBuildSettings.development = false;
				report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
				{
					scenes = scenes,
					locationPathName = output,
					target = BuildTarget.Android,
					targetGroup = BuildTargetGroup.Android
				});
			}
			finally
			{
				EditorUserBuildSettings.buildAppBundle = buildAppBundle;
				EditorUserBuildSettings.development = development;
			}

			if (report.summary.result != BuildResult.Succeeded)
			{
				throw new BuildFailedException($"Android build failed: {report.summary.result}");
			}

			EditorPrefs.SetInt(LastVersionCodeKey, versionCode);
			Debug.Log($"Google Play bundle: {output}, version {PlayerSettings.bundleVersion} (code {versionCode}).");
		}

		[MenuItem("Career XP/Android/Set signing password")]
		public static void OpenPasswordWindow()
		{
			EditorWindow.GetWindow<GooglePlayPasswordWindow>(true, "Android signing password").Show();
		}

		public static void StorePassword(string password)
		{
			if (string.IsNullOrEmpty(password))
			{
				EditorPrefs.DeleteKey(PasswordKey);
				return;
			}

			EditorPrefs.SetString(PasswordKey, password);
		}

		private static void CheckAdvertisingIds()
		{
			const string testPublisher = "ca-app-pub-3940256099942544";
			string settings = File.ReadAllText("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
			string units = File.ReadAllText("Assets/_Project/Runtime/Infrastructure/Advertising/AdMobUnitIds.cs");

			if (settings.Contains(testPublisher) || !units.Contains("ReleaseRewarded = \"ca-app-pub-"))
			{
				throw new BuildFailedException("Set the real AdMob app id and rewarded unit id before a release build.");
			}
		}

		private static void ApplyReleaseSettings()
		{
			PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationIdentifier);
			PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
			PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
			PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
		}

		private static void ApplySigning()
		{
			if (!File.Exists(KeystorePath))
			{
				throw new BuildFailedException($"Upload keystore not found: {KeystorePath}. Run Tools/New-UploadKeystore.ps1.");
			}

			string password = Environment.GetEnvironmentVariable(PasswordVariable);
			if (string.IsNullOrEmpty(password))
			{
				password = EditorPrefs.GetString(PasswordKey, string.Empty);
			}

			if (string.IsNullOrEmpty(password))
			{
				throw new BuildFailedException($"No signing password. Use Career XP/Android/Set signing password or set {PasswordVariable}.");
			}

			PlayerSettings.Android.useCustomKeystore = true;
			PlayerSettings.Android.keystoreName = KeystorePath;
			PlayerSettings.Android.keystorePass = password;
			PlayerSettings.Android.keyaliasName = KeyAlias;
			PlayerSettings.Android.keyaliasPass = password;
		}
	}
}
