using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	[Serializable]
	public sealed class UiIconDefinition
	{
		[SerializeField] private string _id;
		[SerializeField] private Texture2D _texture;
		[SerializeField] private string _fallbackGlyph;

		public UiIconDefinition()
		{
		}

		public UiIconDefinition(string id, Texture2D texture, string fallbackGlyph)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("An icon id is required", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(fallbackGlyph))
			{
				throw new ArgumentException("A fallback glyph is required", nameof(fallbackGlyph));
			}

			_id = id;
			_texture = texture;
			_fallbackGlyph = fallbackGlyph;
		}

		public string Id
		{
			get { return _id; }
		}

		public Texture2D Texture
		{
			get { return _texture; }
		}

		public string FallbackGlyph
		{
			get { return _fallbackGlyph; }
		}
	}

	[CreateAssetMenu(fileName = "UiIconCatalog", menuName = "Career XP/UI/Icon Catalog")]
	public sealed class UiIconCatalog : ScriptableObject
	{
		private const string UnknownIconGlyph = "?";

		[SerializeField] private UiIconDefinition[] _entries = new UiIconDefinition[0];
		private Dictionary<string, UiIconDefinition> _entriesById;

		public void ReplaceEntries(IEnumerable<UiIconDefinition> entries)
		{
			if (entries == null)
			{
				throw new ArgumentNullException(nameof(entries));
			}

			List<UiIconDefinition> entryList = new List<UiIconDefinition>(entries);
			UiIconDefinition[] entryArray = entryList.ToArray();
			Dictionary<string, UiIconDefinition> entriesById = BuildIndex(entryArray);

			_entries = entryArray;
			_entriesById = entriesById;
		}

		public VisualElement CreateIcon(VisualElement parent, string name, string iconId)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("An icon element name is required", nameof(name));
			}

			if (string.IsNullOrWhiteSpace(iconId))
			{
				throw new ArgumentException("An icon id is required", nameof(iconId));
			}

			VisualElement icon = new VisualElement();
			icon.name = name;
			icon.AddToClassList("ui-icon");
			icon.pickingMode = PickingMode.Ignore;

			if (TryGetDefinition(iconId, out UiIconDefinition definition) && definition.Texture != null)
			{
				Image image = new Image();
				image.name = name + "-image";
				image.image = definition.Texture;
				image.scaleMode = ScaleMode.ScaleToFit;
				image.AddToClassList("ui-icon-image");
				icon.Add(image);
				parent.Add(icon);

				return icon;
			}

			string fallbackGlyph = definition == null || string.IsNullOrWhiteSpace(definition.FallbackGlyph)
				? UnknownIconGlyph
				: definition.FallbackGlyph;
			Label fallback = new Label(fallbackGlyph);
			fallback.name = name + "-fallback";
			fallback.AddToClassList("ui-icon-fallback");
			icon.Add(fallback);
			parent.Add(icon);

			string diagnostic = definition == null
				? "UI icon '" + iconId + "' is not registered; using fallback glyph."
				: "UI icon '" + iconId + "' has no texture asset; using fallback glyph.";
			Debug.LogWarning(diagnostic, this);

			return icon;
		}

		private bool TryGetDefinition(string iconId, out UiIconDefinition definition)
		{
			if (_entriesById == null)
			{
				_entriesById = BuildIndex(_entries);
			}

			return _entriesById.TryGetValue(iconId, out definition);
		}

		private static Dictionary<string, UiIconDefinition> BuildIndex(UiIconDefinition[] entries)
		{
			Dictionary<string, UiIconDefinition> entriesById = new Dictionary<string, UiIconDefinition>(StringComparer.Ordinal);

			if (entries == null)
			{
				return entriesById;
			}

			for (int index = 0; index < entries.Length; index++)
			{
				UiIconDefinition entry = entries[index];

				if (entry == null || string.IsNullOrWhiteSpace(entry.Id))
				{
					throw new InvalidOperationException("The UI icon catalog contains an entry without an id");
				}

				if (entriesById.ContainsKey(entry.Id))
				{
					throw new InvalidOperationException("The UI icon catalog contains duplicate id '" + entry.Id + "'");
				}

				entriesById.Add(entry.Id, entry);
			}

			return entriesById;
		}

		private void OnValidate()
		{
			_entriesById = null;
		}
	}
}