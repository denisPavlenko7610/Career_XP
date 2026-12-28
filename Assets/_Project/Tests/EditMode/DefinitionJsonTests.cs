using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	public sealed class DefinitionJsonTests
	{
		private const string PresetsPath = "Definitions/Classic/PcPresets.json";
		private const string RequirementsPath = "Definitions/Classic/Requirements.json";

		private const string ValidRequirements = "{\"schemaVersion\":1,\"requirements\":[{\"id\":\"classic.requirement.senior\",\"root\":{\"all\":[{\"rank\":\"classic.rank.05\"},{\"any\":[{\"course\":\"classic.course.sql\"},{\"software\":\"classic.software.ide\"}]},{\"minKarma\":-100},{\"minPcRating\":50},{\"tournamentWins\":0},{\"minXp\":150}]}}]}";

		private static string GameDataRoot
		{
			get { return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Content", "GameData")); }
		}

		private static string Preset(string id = "classic.preset.1", string tier = "1", string equipment = "\"classic.pc.cpu.1\",\"classic.pc.gpu.1\"")
		{
			return "{\"id\":\"" + id + "\",\"nameKey\":\"k\",\"tier\":" + tier + ",\"expectedPriceMinor\":25000,\"expectedRating\":25,\"equipment\":[" + equipment + "]}";
		}

		private static string Presets(params string[] items)
		{
			return "{\"schemaVersion\":1,\"presets\":[" + string.Join(",", items) + "]}";
		}

		private static CatalogImportException Refused(string text, string path = PresetsPath)
		{
			return Assert.Throws<CatalogImportException>(() => DefinitionJson.ReadPcPresets(path, text));
		}

		private static CatalogImportException RefusedRequirement(string root)
		{
			string text = "{\"schemaVersion\":1,\"requirements\":[{\"id\":\"classic.requirement.a\",\"root\":" + root + "}]}";

			return Assert.Throws<CatalogImportException>(() => DefinitionJson.ReadRequirements(RequirementsPath, text));
		}

		private static string Nest(int levels)
		{
			string node = "{\"minPcRating\":1}";

			for (int i = 0; i < levels; i++)
			{
				node = "{\"all\":[" + node + "]}";
			}

			return node;
		}

		[Test]
		public void ReadPcPresets_RealGameData_KeepsEveryNestedEquipmentList()
		{
			string text = File.ReadAllText(Path.Combine(GameDataRoot, PresetsPath), Encoding.UTF8);

			ContentCatalog<PcPresetDefinition> catalog = DefinitionJson.ReadPcPresets(PresetsPath, text);

			Assert.AreEqual(5, catalog.Count);

			foreach (PcPresetDefinition preset in catalog.All)
			{
				Assert.AreEqual(6, preset.EquipmentIds.Count, preset.Id.Value);
			}

			Assert.AreEqual("classic.pc.internet.1", catalog.Get(ContentId.Create("classic.preset.1")).EquipmentIds[5].Value);
			Assert.AreEqual(600000, catalog.Get(ContentId.Create("classic.preset.5")).ExpectedPriceMinor);
		}

		[Test]
		public void PcPresets_ExportThenImport_PreservesAllValues()
		{
			string text = File.ReadAllText(Path.Combine(GameDataRoot, PresetsPath), Encoding.UTF8);
			ContentCatalog<PcPresetDefinition> original = DefinitionJson.ReadPcPresets(PresetsPath, text);

			string exported = DefinitionJson.WritePcPresets(original);
			ContentCatalog<PcPresetDefinition> restored = DefinitionJson.ReadPcPresets(PresetsPath, exported);

			Assert.AreEqual(original.Count, restored.Count);

			for (int i = 0; i < original.Count; i++)
			{
				PcPresetDefinition a = original.All[i];
				PcPresetDefinition b = restored.All[i];

				Assert.AreEqual(a.Id, b.Id);
				Assert.AreEqual(a.NameKey, b.NameKey);
				Assert.AreEqual(a.Tier, b.Tier);
				Assert.AreEqual(a.ExpectedPriceMinor, b.ExpectedPriceMinor);
				Assert.AreEqual(a.ExpectedRating, b.ExpectedRating);
				CollectionAssert.AreEqual(a.EquipmentIds, b.EquipmentIds);
			}

			Assert.AreEqual(exported, DefinitionJson.WritePcPresets(restored));
		}

		[Test]
		public void WritePcPresets_NullCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => DefinitionJson.WritePcPresets(null));

			Assert.AreEqual("catalog", exception.ParamName);
		}

		[Test]
		public void Requirements_ExportThenImport_PreservesNestedTree()
		{
			ContentCatalog<RequirementDefinition> original = DefinitionJson.ReadRequirements(RequirementsPath, ValidRequirements);

			string exported = DefinitionJson.WriteRequirements(original);
			ContentCatalog<RequirementDefinition> restored = DefinitionJson.ReadRequirements(RequirementsPath, exported);

			RequirementNode root = restored.Get(ContentId.Create("classic.requirement.senior")).Root;

			Assert.AreEqual(RequirementKind.All, root.Kind);
			Assert.AreEqual(6, root.Children.Count);
			Assert.AreEqual("classic.rank.05", root.Children[0].Reference.Value);
			Assert.AreEqual(RequirementKind.Any, root.Children[1].Kind);
			Assert.AreEqual("classic.course.sql", root.Children[1].Children[0].Reference.Value);
			Assert.AreEqual("classic.software.ide", root.Children[1].Children[1].Reference.Value);
			Assert.AreEqual(-100, root.Children[2].Amount);
			Assert.AreEqual(50, root.Children[3].Amount);
			Assert.AreEqual(0, root.Children[4].Amount);
			Assert.AreEqual(RequirementKind.MinXp, root.Children[5].Kind);
			Assert.AreEqual(150, root.Children[5].Amount);
			Assert.AreEqual(exported, DefinitionJson.WriteRequirements(restored));
		}

		[Test]
		public void WriteRequirements_NullCatalog_ThrowsArgumentNullException()
		{
			ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => DefinitionJson.WriteRequirements(null));

			Assert.AreEqual("catalog", exception.ParamName);
		}

		[Test]
		public void Requirements_MaximumDepth_IsAccepted()
		{
			string text = "{\"schemaVersion\":1,\"requirements\":[{\"id\":\"classic.requirement.a\",\"root\":" + Nest(RequirementNode.MaximumDepth - 1) + "}]}";

			ContentCatalog<RequirementDefinition> catalog = DefinitionJson.ReadRequirements(RequirementsPath, text);

			Assert.AreEqual(RequirementNode.MaximumDepth, catalog.All[0].Root.Depth);
		}

		[Test]
		public void Requirements_DepthAboveMaximum_IsRefusedWithIdAndPath()
		{
			string text = "{\"schemaVersion\":1,\"requirements\":[{\"id\":\"classic.requirement.a\",\"root\":" + Nest(RequirementNode.MaximumDepth) + "}]}";

			CatalogImportException exception = Assert.Throws<CatalogImportException>(() => DefinitionJson.ReadRequirements(RequirementsPath, text));

			StringAssert.Contains(RequirementsPath, exception.Message);
			StringAssert.Contains("$.requirements[0]", exception.Message);
			StringAssert.Contains("classic.requirement.a.All", exception.Message);
		}

		[Test]
		public void ReadPcPresets_SyntaxError_ReportsPathAndLine()
		{
			CatalogImportException exception = Refused("{\n\"schemaVersion\": 1,\n\"presets\": [\n}");

			StringAssert.Contains(PresetsPath, exception.Message);
			StringAssert.Contains("invalid JSON", exception.Message);
			Assert.AreEqual(4, exception.Line);
		}

		[Test]
		public void ReadPcPresets_EmptyText_IsRefused()
		{
			StringAssert.Contains("empty", Refused("  ").Message);
		}

		[Test]
		public void ReadPcPresets_WrongSchemaVersion_IsRefused()
		{
			StringAssert.Contains("$.schemaVersion", Refused("{\"schemaVersion\":2,\"presets\":[]}").Message);
		}

		[Test]
		public void ReadPcPresets_UnknownField_IsRefusedWithPath()
		{
			string preset = Preset().Replace("\"tier\":1", "\"tier\":1,\"bonus\":5");

			StringAssert.Contains("$.presets[0].bonus unknown field", Refused(Presets(preset)).Message);
		}

		[Test]
		public void ReadPcPresets_WrongFieldType_IsRefusedWithPath()
		{
			string message = Refused(Presets(Preset(tier: "\"high\""))).Message;

			StringAssert.Contains("$.presets[0].tier", message);
			StringAssert.Contains("integer", message);
		}

		[Test]
		public void ReadPcPresets_EmptyEquipment_IsRefusedWithIdAndField()
		{
			string message = Refused(Presets(Preset(equipment: string.Empty))).Message;

			StringAssert.Contains("classic.preset.1.equipment", message);
		}

		[Test]
		public void ReadPcPresets_DuplicateEquipment_IsRefused()
		{
			string message = Refused(Presets(Preset(equipment: "\"classic.pc.cpu.1\",\"classic.pc.cpu.1\""))).Message;

			StringAssert.Contains("duplicate classic.pc.cpu.1", message);
		}

		[Test]
		public void ReadPcPresets_MalformedEquipmentId_IsRefusedWithPath()
		{
			string message = Refused(Presets(Preset(equipment: "\"Not An Id\""))).Message;

			StringAssert.Contains("$.presets[0].equipment[0]", message);
		}

		[Test]
		public void ReadPcPresets_DuplicatePresetId_IsRefused()
		{
			string message = Refused(Presets(Preset(), Preset())).Message;

			StringAssert.Contains("Duplicate id classic.preset.1", message);
		}

		[Test]
		public void ReadPcPresets_ZeroTier_IsRefusedWithIdAndField()
		{
			StringAssert.Contains("classic.preset.1.tier", Refused(Presets(Preset(tier: "0"))).Message);
		}

		[Test]
		public void PcPreset_EquipmentList_CannotBeModified()
		{
			ContentCatalog<PcPresetDefinition> catalog = DefinitionJson.ReadPcPresets(PresetsPath, Presets(Preset()));

			IList<ContentId> list = (IList<ContentId>)catalog.All[0].EquipmentIds;

			Assert.Throws<System.NotSupportedException>(() => list.Add(ContentId.Create("classic.pc.cpu.2")));
		}

		[Test]
		public void ReadRequirements_NodeWithTwoProperties_IsRefused()
		{
			StringAssert.Contains("exactly one", RefusedRequirement("{\"rank\":\"classic.rank.01\",\"minKarma\":1}").Message);
		}

		[Test]
		public void ReadRequirements_UnknownKind_IsRefusedWithPath()
		{
			StringAssert.Contains("$.requirements[0].root.house unknown requirement", RefusedRequirement("{\"house\":\"classic.housing.1\"}").Message);
		}

		[Test]
		public void ReadRequirements_EmptyGroup_IsRefused()
		{
			StringAssert.Contains("classic.requirement.a.All", RefusedRequirement("{\"all\":[]}").Message);
		}

		[Test]
		public void ReadRequirements_NegativePcRating_IsRefused()
		{
			StringAssert.Contains("classic.requirement.a.MinPcRating", RefusedRequirement("{\"minPcRating\":-1}").Message);
		}

		[Test]
		public void ReadRequirements_BadReferenceId_IsRefusedWithPath()
		{
			StringAssert.Contains("$.requirements[0].root.rank", RefusedRequirement("{\"rank\":\"Bad Id\"}").Message);
		}
	}
}
