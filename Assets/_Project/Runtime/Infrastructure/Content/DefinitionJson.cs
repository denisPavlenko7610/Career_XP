using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace CareerXP.Infrastructure.Content
{
	public static class DefinitionJson
	{
		public const int SchemaVersion = 1;
		public const string PcPresetsPath = "Definitions/Classic/PcPresets.json";

		private const string SchemaVersionField = "schemaVersion";
		private const string PresetsField = "presets";
		private const string RequirementsField = "requirements";

		private static readonly string[] PresetFields = { "id", "nameKey", "tier", "expectedPriceMinor", "expectedRating", "equipment" };
		private static readonly string[] RequirementFields = { "id", "root" };

		public static ContentCatalog<PcPresetDefinition> ReadPcPresets(string path, string text)
		{
			return ReadCatalog(path, text, PresetsField, (element, where) => ReadPreset(path, element, where));
		}

		public static ContentCatalog<RequirementDefinition> ReadRequirements(string path, string text)
		{
			return ReadCatalog(path, text, RequirementsField, (element, where) => ReadRequirement(path, element, where));
		}

		public static string WritePcPresets(ContentCatalog<PcPresetDefinition> catalog)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			return Write(PresetsField, catalog.All, (writer, preset) =>
			{
				writer.WriteString("id", preset.Id.Value);
				writer.WriteString("nameKey", preset.NameKey);
				writer.WriteNumber("tier", preset.Tier);
				writer.WriteNumber("expectedPriceMinor", preset.ExpectedPriceMinor);
				writer.WriteNumber("expectedRating", preset.ExpectedRating);
				writer.WriteStartArray("equipment");

				foreach (ContentId equipmentId in preset.EquipmentIds)
				{
					writer.WriteStringValue(equipmentId.Value);
				}

				writer.WriteEndArray();
			});
		}

		public static string WriteRequirements(ContentCatalog<RequirementDefinition> catalog)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			return Write(RequirementsField, catalog.All, (writer, requirement) =>
			{
				writer.WriteString("id", requirement.Id.Value);
				writer.WritePropertyName("root");
				WriteNode(writer, requirement.Root);
			});
		}

		private static ContentCatalog<T> ReadCatalog<T>(string path, string text, string arrayField, Func<JsonElement, string, T> readItem) where T : IContentDefinition
		{
			JsonDocument document = Parse(path, text);

			using (document)
			{
				JsonElement root = document.RootElement;

				if (root.ValueKind != JsonValueKind.Object)
				{
					throw Fail(path, "$", "must be an object");
				}

				RejectUnknown(path, root, "$", SchemaVersionField, arrayField);

				int version = ReadInt(path, root, "$", SchemaVersionField);

				if (version != SchemaVersion)
				{
					throw Fail(path, "$." + SchemaVersionField, "is " + version + ", expected " + SchemaVersion);
				}

				if (!root.TryGetProperty(arrayField, out JsonElement array) || array.ValueKind != JsonValueKind.Array)
				{
					throw Fail(path, "$." + arrayField, "must be an array");
				}

				List<T> items = new List<T>();
				int index = 0;

				foreach (JsonElement element in array.EnumerateArray())
				{
					string where = "$." + arrayField + "[" + index + "]";

					try
					{
						items.Add(readItem(element, where));
					}
					catch (ArgumentException exception)
					{
						throw new CatalogImportException(path, 0, where + ": " + exception.Message, exception);
					}

					index++;
				}

				try
				{
					return new ContentCatalog<T>(items);
				}
				catch (ArgumentException exception)
				{
					throw new CatalogImportException(path, 0, "$." + arrayField + ": " + exception.Message, exception);
				}
			}
		}

		private static PcPresetDefinition ReadPreset(string path, JsonElement element, string where)
		{
			RequireObject(path, element, where);
			RejectUnknown(path, element, where, PresetFields);

			ContentId id = ReadId(path, element, where, "id");
			List<ContentId> equipment = new List<ContentId>();

			if (!element.TryGetProperty("equipment", out JsonElement items) || items.ValueKind != JsonValueKind.Array)
			{
				throw Fail(path, where + ".equipment", "must be an array of ids");
			}

			int index = 0;

			foreach (JsonElement item in items.EnumerateArray())
			{
				equipment.Add(ParseId(path, item, where + ".equipment[" + index + "]"));
				index++;
			}

			return new PcPresetDefinition(
				id,
				ReadString(path, element, where, "nameKey"),
				ReadInt(path, element, where, "tier"),
				ReadLong(path, element, where, "expectedPriceMinor"),
				ReadInt(path, element, where, "expectedRating"),
				equipment);
		}

		private static RequirementDefinition ReadRequirement(string path, JsonElement element, string where)
		{
			RequireObject(path, element, where);
			RejectUnknown(path, element, where, RequirementFields);

			ContentId id = ReadId(path, element, where, "id");

			if (!element.TryGetProperty("root", out JsonElement root))
			{
				throw Fail(path, where + ".root", "is missing");
			}

			return new RequirementDefinition(id, ReadNode(path, id, root, where + ".root"));
		}

		private static RequirementNode ReadNode(string path, ContentId owner, JsonElement element, string where)
		{
			RequireObject(path, element, where);

			JsonProperty? only = null;
			int count = 0;

			foreach (JsonProperty property in element.EnumerateObject())
			{
				only = property;
				count++;
			}

			if (count != 1)
			{
				throw Fail(path, where, "must hold exactly one of all, any, rank, course, software, minKarma, minPcRating, tournamentWins, minXp, found " + count);
			}

			JsonProperty node = only.Value;
			string here = where + "." + node.Name;

			switch (node.Name)
			{
				case "all":
					return RequirementNode.All(owner, ReadChildren(path, owner, node.Value, here));
				case "any":
					return RequirementNode.Any(owner, ReadChildren(path, owner, node.Value, here));
				case "rank":
					return RequirementNode.OfReference(owner, RequirementKind.Rank, ParseId(path, node.Value, here));
				case "course":
					return RequirementNode.OfReference(owner, RequirementKind.Course, ParseId(path, node.Value, here));
				case "software":
					return RequirementNode.OfReference(owner, RequirementKind.Software, ParseId(path, node.Value, here));
				case "minKarma":
					return RequirementNode.OfAmount(owner, RequirementKind.MinKarma, ParseInt(path, node.Value, here));
				case "minPcRating":
					return RequirementNode.OfAmount(owner, RequirementKind.MinPcRating, ParseInt(path, node.Value, here));
				case "tournamentWins":
					return RequirementNode.OfAmount(owner, RequirementKind.TournamentWins, ParseInt(path, node.Value, here));
				case "minXp":
					return RequirementNode.OfAmount(owner, RequirementKind.MinXp, ParseInt(path, node.Value, here));
			}

			throw Fail(path, here, "unknown requirement '" + node.Name + "'");
		}

		private static List<RequirementNode> ReadChildren(string path, ContentId owner, JsonElement element, string where)
		{
			if (element.ValueKind != JsonValueKind.Array)
			{
				throw Fail(path, where, "must be an array");
			}

			List<RequirementNode> children = new List<RequirementNode>();
			int index = 0;

			foreach (JsonElement child in element.EnumerateArray())
			{
				children.Add(ReadNode(path, owner, child, where + "[" + index + "]"));
				index++;
			}

			return children;
		}

		private static void WriteNode(Utf8JsonWriter writer, RequirementNode node)
		{
			writer.WriteStartObject();

			switch (node.Kind)
			{
				case RequirementKind.All:
				case RequirementKind.Any:
					writer.WriteStartArray(node.Kind == RequirementKind.All ? "all" : "any");

					foreach (RequirementNode child in node.Children)
					{
						WriteNode(writer, child);
					}

					writer.WriteEndArray();

					break;
				case RequirementKind.Rank:
					writer.WriteString("rank", node.Reference.Value);

					break;
				case RequirementKind.Course:
					writer.WriteString("course", node.Reference.Value);

					break;
				case RequirementKind.Software:
					writer.WriteString("software", node.Reference.Value);

					break;
				case RequirementKind.MinKarma:
					writer.WriteNumber("minKarma", node.Amount);

					break;
				case RequirementKind.MinPcRating:
					writer.WriteNumber("minPcRating", node.Amount);

					break;
				case RequirementKind.TournamentWins:
					writer.WriteNumber("tournamentWins", node.Amount);

					break;
				case RequirementKind.MinXp:
					writer.WriteNumber("minXp", node.Amount);

					break;
			}

			writer.WriteEndObject();
		}

		private static string Write<T>(string arrayField, IReadOnlyList<T> items, Action<Utf8JsonWriter, T> writeItem)
		{
			JsonWriterOptions options = new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

			using (MemoryStream stream = new MemoryStream())
			{
				using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
				{
					writer.WriteStartObject();
					writer.WriteNumber(SchemaVersionField, SchemaVersion);
					writer.WriteStartArray(arrayField);

					foreach (T item in items)
					{
						writer.WriteStartObject();
						writeItem(writer, item);
						writer.WriteEndObject();
					}

					writer.WriteEndArray();
					writer.WriteEndObject();
				}

				return Encoding.UTF8.GetString(stream.ToArray()).Replace("\r\n", "\n") + "\n";
			}
		}

		private static JsonDocument Parse(string path, string text)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				throw new CatalogImportException(path, 0, "file is empty");
			}

			try
			{
				return JsonDocument.Parse(text);
			}
			catch (JsonException exception)
			{
				int line = exception.LineNumber.HasValue ? (int)exception.LineNumber.Value + 1 : 0;

				throw new CatalogImportException(path, line, "invalid JSON: " + exception.Message, exception);
			}
		}

		private static void RequireObject(string path, JsonElement element, string where)
		{
			if (element.ValueKind != JsonValueKind.Object)
			{
				throw Fail(path, where, "must be an object");
			}
		}

		private static void RejectUnknown(string path, JsonElement element, string where, params string[] allowed)
		{
			foreach (JsonProperty property in element.EnumerateObject())
			{
				if (Array.IndexOf(allowed, property.Name) < 0)
				{
					throw Fail(path, where + "." + property.Name, "unknown field");
				}
			}
		}

		private static string ReadString(string path, JsonElement element, string where, string name)
		{
			if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
			{
				throw Fail(path, where + "." + name, "must be a string");
			}

			return value.GetString();
		}

		private static int ReadInt(string path, JsonElement element, string where, string name)
		{
			if (!element.TryGetProperty(name, out JsonElement value))
			{
				throw Fail(path, where + "." + name, "is missing");
			}

			return ParseInt(path, value, where + "." + name);
		}

		private static long ReadLong(string path, JsonElement element, string where, string name)
		{
			if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out long number))
			{
				throw Fail(path, where + "." + name, "must be an integer");
			}

			return number;
		}

		private static ContentId ReadId(string path, JsonElement element, string where, string name)
		{
			if (!element.TryGetProperty(name, out JsonElement value))
			{
				throw Fail(path, where + "." + name, "is missing");
			}

			return ParseId(path, value, where + "." + name);
		}

		private static int ParseInt(string path, JsonElement value, string where)
		{
			if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int number))
			{
				throw Fail(path, where, "must be an integer");
			}

			return number;
		}

		private static ContentId ParseId(string path, JsonElement value, string where)
		{
			if (value.ValueKind != JsonValueKind.String || !ContentId.TryCreate(value.GetString(), out ContentId id))
			{
				throw Fail(path, where, "must be a valid content id");
			}

			return id;
		}

		private static CatalogImportException Fail(string path, string where, string message)
		{
			return new CatalogImportException(path, 0, where + " " + message);
		}
	}
}
