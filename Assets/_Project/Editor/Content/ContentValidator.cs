using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;

namespace CareerXP.Editor.Content
{
	public static class ContentValidator
	{
		public const string ManifestPath = "CatalogManifest.csv";
		public const string EquipmentPath = "Catalogs/Classic/Equipment.csv";
		public const string DefinitionsFolder = "Definitions";

		public static IReadOnlyList<ContentIssue> Validate(string root)
		{
			List<ContentIssue> issues = new List<ContentIssue>();

			if (!File.Exists(Path.Combine(root, ManifestPath)))
			{
				issues.Add(new ContentIssue(ManifestPath, 0, "file is missing"));

				return issues;
			}

			HashSet<string> listed = ValidateManifest(root, issues);

			ValidateUnlistedFiles(root, listed, issues);
			ValidateClassicCatalog(root, issues);
			ValidateDefinitions(root, issues);

			return issues;
		}

		private static HashSet<string> ValidateManifest(string root, List<ContentIssue> issues)
		{
			HashSet<string> listed = new HashSet<string>();
			CatalogTable manifest;

			try
			{
				manifest = CatalogTable.Parse(ManifestPath, Read(root, ManifestPath), "path", "rowCount");
			}
			catch (CatalogImportException exception)
			{
				issues.Add(Issue(exception));

				return listed;
			}

			foreach (CatalogRow row in manifest.Rows)
			{
				string path;
				int declared;

				try
				{
					path = row.GetString("path");
					declared = row.GetInt("rowCount");
				}
				catch (CatalogImportException exception)
				{
					issues.Add(Issue(exception));

					continue;
				}

				if (!listed.Add(path))
				{
					issues.Add(new ContentIssue(ManifestPath, row.Line, "duplicate path " + path));

					continue;
				}

				if (!File.Exists(Path.Combine(root, path)))
				{
					issues.Add(new ContentIssue(ManifestPath, row.Line, "listed file not found: " + path));

					continue;
				}

				try
				{
					CatalogTable table = CatalogTable.Parse(path, Read(root, path));

					if (table.RowCount != declared)
					{
						issues.Add(new ContentIssue(ManifestPath, row.Line, path + " declares " + declared + " rows, found " + table.RowCount));
					}
				}
				catch (CatalogImportException exception)
				{
					issues.Add(Issue(exception));
				}
			}

			return listed;
		}

		private static void ValidateUnlistedFiles(string root, HashSet<string> listed, List<ContentIssue> issues)
		{
			foreach (string file in Directory.GetFiles(root, "*.csv", SearchOption.AllDirectories))
			{
				string relative = RelativePath(root, file);

				if (relative != ManifestPath && !listed.Contains(relative))
				{
					issues.Add(new ContentIssue(relative, 0, "CSV file is not listed in " + ManifestPath));
				}
			}
		}

		private static void ValidateClassicCatalog(string root, List<ContentIssue> issues)
		{
			try
			{
				new ClassicCatalogLoader(path => Read(root, path)).Load();
				new WorldCatalogLoader(path => Read(root, path)).Load();
				StartingConfigLoader.Load(path => Read(root, path));
				GameCalendarLoader.Load(path => Read(root, path));
				NeedsConfigLoader.Load(path => Read(root, path));
				KarmaScaleLoader.Load(path => Read(root, path));
			}
			catch (CatalogImportException exception)
			{
				issues.Add(Issue(exception));
			}
			catch (IOException exception)
			{
				issues.Add(new ContentIssue("Catalogs/Classic", 0, exception.Message));
			}
		}

		private static void ValidateDefinitions(string root, List<ContentIssue> issues)
		{
			string folder = Path.Combine(root, DefinitionsFolder);

			if (!Directory.Exists(folder))
			{
				return;
			}

			foreach (string file in Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories))
			{
				string relative = RelativePath(root, file);

				if (issues.Exists(issue => issue.Path == relative))
				{
					continue;
				}

				if (relative != DefinitionJson.PcPresetsPath)
				{
					issues.Add(new ContentIssue(relative, 0, "no reader is registered for this definition file"));

					continue;
				}

				try
				{
					ContentCatalog<PcPresetDefinition> presets = DefinitionJson.ReadPcPresets(relative, Read(root, relative));

					ValidatePresetEquipment(root, relative, presets, issues);
				}
				catch (CatalogImportException exception)
				{
					issues.Add(Issue(exception));
				}
			}
		}

		private static void ValidatePresetEquipment(string root, string path, ContentCatalog<PcPresetDefinition> presets, List<ContentIssue> issues)
		{
			HashSet<string> equipment = new HashSet<string>();

			try
			{
				foreach (CatalogRow row in CatalogTable.Parse(EquipmentPath, Read(root, EquipmentPath), "id").Rows)
				{
					equipment.Add(row.GetString("id"));
				}
			}
			catch (Exception exception) when (exception is CatalogImportException || exception is IOException)
			{
				issues.Add(new ContentIssue(path, 0, "cannot check equipment references: " + exception.Message));

				return;
			}

			foreach (PcPresetDefinition preset in presets.All)
			{
				foreach (ContentId equipmentId in preset.EquipmentIds)
				{
					if (!equipment.Contains(equipmentId.Value))
					{
						issues.Add(new ContentIssue(path, 0, preset.Id.Value + ".equipment refers to unknown item " + equipmentId.Value));
					}
				}
			}
		}

		private static ContentIssue Issue(CatalogImportException exception)
		{
			return new ContentIssue(exception.Table, exception.Line, exception.Detail);
		}

		private static string Read(string root, string relative)
		{
			return File.ReadAllText(Path.Combine(root, relative), new UTF8Encoding(false));
		}

		private static string RelativePath(string root, string file)
		{
			string fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;

			return Path.GetFullPath(file).Substring(fullRoot.Length).Replace('\\', '/');
		}
	}
}
