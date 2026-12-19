using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace CareerXP.Editor.Content
{
	public static class GameDataAddressables
	{
		public const string Root = "Assets/_Project/Content/GameData";
		public const string SettingsFolder = "Assets/_Project/Settings/Addressables";
		public const string GroupName = "GameData";

		[MenuItem("Career XP/Content/Sync GameData Addressables")]
		public static void Sync()
		{
			AssetDatabase.Refresh();

			AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(false);

			if (settings == null)
			{
				settings = AddressableAssetSettings.Create(SettingsFolder, "AddressableAssetSettings", true, true);
				AddressableAssetSettingsDefaultObject.Settings = settings;
			}

			AddressableAssetGroup group = settings.FindGroup(GroupName);

			if (group == null)
			{
				group = settings.CreateGroup(GroupName, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
			}

			HashSet<string> expected = new HashSet<string>();
			string[] patterns = { "*.csv", "*.json" };

			foreach (string pattern in patterns)
			{
				foreach (string file in Directory.GetFiles(Root, pattern, SearchOption.AllDirectories))
				{
					string assetPath = file.Replace('\\', '/');
					string guid = AssetDatabase.AssetPathToGUID(assetPath);

					if (string.IsNullOrEmpty(guid))
					{
						continue;
					}

					AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
					entry.address = assetPath.Substring(Root.Length + 1);
					expected.Add(guid);
				}
			}

			List<AddressableAssetEntry> stale = new List<AddressableAssetEntry>();

			foreach (AddressableAssetEntry entry in group.entries)
			{
				if (!expected.Contains(entry.guid))
				{
					stale.Add(entry);
				}
			}

			foreach (AddressableAssetEntry entry in stale)
			{
				settings.RemoveAssetEntry(entry.guid, false);
			}

			settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
			AssetDatabase.SaveAssets();
		}
	}
}
