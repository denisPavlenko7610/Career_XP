using System;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public enum UiStatusKind
	{
		Neutral,
		Positive,
		Warning,
		Negative
	}

	public static class SharedUiComponents
	{
		public const string StatTileLabelSuffix = "-label";
		public const string StatTileValueSuffix = "-value";
		public const string SectionTitleSuffix = "-title";
		public const string SectionContentSuffix = "-content";
		public const string StatusIconGlyphSuffix = "-glyph";
		public const string EmptyStatusClass = "ui-status--empty";

		public const string CardBannerName = "card-banner";

		public static VisualElement CreateSplit(VisualElement root, string pictureName, out VisualElement picture)
		{
			if (root == null)
			{
				throw new ArgumentNullException(nameof(root));
			}

			root.AddToClassList("split-panel");
			picture = new VisualElement();
			picture.name = pictureName;
			picture.pickingMode = PickingMode.Ignore;
			picture.AddToClassList("split-picture");
			root.Add(picture);

			VisualElement content = new VisualElement();
			content.AddToClassList("split-content");
			root.Add(content);

			return content;
		}

		public static Button CreateSubTab(VisualElement parent, string name, Action onClick)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			Button tab = new Button(onClick);
			tab.name = name;
			tab.AddToClassList("sub-tab");
			parent.Add(tab);

			return tab;
		}

		public static void AddItemPicture(VisualElement card, string picture)
		{
			if (card == null)
			{
				throw new ArgumentNullException(nameof(card));
			}

			if (string.IsNullOrWhiteSpace(picture))
			{
				throw new ArgumentException("An item picture is required", nameof(picture));
			}

			VisualElement element = new VisualElement();
			element.pickingMode = PickingMode.Ignore;
			element.AddToClassList("ui-item-picture");
			element.AddToClassList("room-item--" + picture);
			card.Add(element);
			card.AddToClassList("ui-card--pictured");
		}

		public static void SetVisible(VisualElement element, bool isVisible)
		{
			if (element == null)
			{
				throw new ArgumentNullException(nameof(element));
			}

			element.style.display = isVisible ? StyleKeyword.Null : DisplayStyle.None;
		}

		public static void ArrangeAsRow(VisualElement card)
		{
			if (card == null)
			{
				throw new ArgumentNullException(nameof(card));
			}

			VisualElement info = new VisualElement();
			info.AddToClassList("ui-row-info");

			for (int index = 0; index < card.childCount; index++)
			{
				VisualElement child = card[index];

				if (child is Button || child.name == CardBannerName)
				{
					continue;
				}

				info.Add(child);
				index--;
			}

			card.Insert(0, info);
			card.AddToClassList("ui-row");
		}

		public static VisualElement AddCardBanner(VisualElement card, string theme)
		{
			if (card == null)
			{
				throw new ArgumentNullException(nameof(card));
			}

			if (string.IsNullOrWhiteSpace(theme))
			{
				throw new ArgumentException("A banner theme is required", nameof(theme));
			}

			VisualElement banner = new VisualElement();
			banner.name = CardBannerName;
			banner.pickingMode = PickingMode.Ignore;
			banner.AddToClassList("ui-card-banner");
			banner.AddToClassList("ui-card-banner--" + theme);

			VisualElement emblem = new VisualElement();
			emblem.pickingMode = PickingMode.Ignore;
			emblem.AddToClassList("ui-card-banner-emblem");

			VisualElement icon = new VisualElement();
			icon.pickingMode = PickingMode.Ignore;
			icon.AddToClassList("ui-card-banner-icon");

			emblem.Add(icon);
			banner.Add(emblem);
			card.Insert(0, banner);
			card.AddToClassList("ui-card--bannered");
			card.AddToClassList("ui-card--" + theme);

			return banner;
		}

		public static void SetStatusText(Label label, string text)
		{
			if (label == null)
			{
				throw new ArgumentNullException(nameof(label));
			}

			string value = text ?? string.Empty;
			label.text = value;
			label.EnableInClassList(EmptyStatusClass, value.Length == 0);
		}

		public static VisualElement CreateCard(VisualElement parent, string name)
		{
			ValidateParentAndName(parent, name);

			VisualElement card = new VisualElement();
			card.name = name;
			card.AddToClassList("ui-card");
			card.AddToClassList("layout-column");
			card.AddToClassList("surface");
			card.AddToClassList("padding-4");
			parent.Add(card);

			return card;
		}

		public static VisualElement CreateStatTile(VisualElement parent, string name, string labelText, string valueText)
		{
			ValidateParentAndName(parent, name);

			if (labelText == null)
			{
				throw new ArgumentNullException(nameof(labelText));
			}

			if (valueText == null)
			{
				throw new ArgumentNullException(nameof(valueText));
			}

			VisualElement tile = new VisualElement();
			tile.name = name;
			tile.AddToClassList("ui-stat-tile");
			tile.AddToClassList("layout-column");
			tile.AddToClassList("surface-raised");
			tile.AddToClassList("padding-2");

			Label label = new Label(labelText);
			label.name = name + StatTileLabelSuffix;
			label.AddToClassList("ui-stat-tile-label");
			label.AddToClassList("text-caption");
			label.AddToClassList("text-secondary");
			ApplyWrapping(label);

			Label value = new Label(valueText);
			value.name = name + StatTileValueSuffix;
			value.AddToClassList("ui-stat-tile-value");
			value.AddToClassList("text-financial");
			value.AddToClassList("text-primary");
			ApplyWrapping(value);

			tile.Add(label);
			tile.Add(value);
			parent.Add(tile);

			return tile;
		}

		public static void SetStatTileValue(VisualElement tile, string valueText)
		{
			if (tile == null)
			{
				throw new ArgumentNullException(nameof(tile));
			}

			if (valueText == null)
			{
				throw new ArgumentNullException(nameof(valueText));
			}

			Label value = tile.Q<Label>(tile.name + StatTileValueSuffix);

			if (value == null)
			{
				throw new InvalidOperationException("The stat tile has no value label");
			}

			value.text = valueText;
		}

		public static VisualElement CreateSection(VisualElement parent, string name, string titleText)
		{
			ValidateParentAndName(parent, name);

			if (titleText == null)
			{
				throw new ArgumentNullException(nameof(titleText));
			}

			VisualElement section = new VisualElement();
			section.name = name;
			section.AddToClassList("ui-section");
			section.AddToClassList("layout-column");

			Label title = new Label(titleText);
			title.name = name + SectionTitleSuffix;
			title.AddToClassList("ui-section-title");
			title.AddToClassList("text-title");
			title.AddToClassList("text-primary");
			ApplyWrapping(title);

			VisualElement content = new VisualElement();
			content.name = name + SectionContentSuffix;
			content.AddToClassList("ui-section-content");
			content.AddToClassList("layout-column");

			section.Add(title);
			section.Add(content);
			parent.Add(section);

			return section;
		}

		public static VisualElement CreateSeparator(VisualElement parent, string name)
		{
			ValidateParentAndName(parent, name);

			VisualElement separator = new VisualElement();
			separator.name = name;
			separator.AddToClassList("ui-separator");
			separator.pickingMode = PickingMode.Ignore;
			parent.Add(separator);

			return separator;
		}

		public static VisualElement CreateStatusIcon(
			VisualElement parent,
			string name,
			UiStatusKind status,
			string localizedDescription
		)
		{
			ValidateParentAndName(parent, name);

			if (string.IsNullOrWhiteSpace(localizedDescription))
			{
				throw new ArgumentException("A localized status description is required", nameof(localizedDescription));
			}

			string glyph;
			string statusClass;

			switch (status)
			{
				case UiStatusKind.Neutral:
					glyph = "i";
					statusClass = "ui-status-icon--neutral";
					break;
				case UiStatusKind.Positive:
					glyph = "✓";
					statusClass = "ui-status-icon--positive";
					break;
				case UiStatusKind.Warning:
					glyph = "!";
					statusClass = "ui-status-icon--warning";
					break;
				case UiStatusKind.Negative:
					glyph = "×";
					statusClass = "ui-status-icon--negative";
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown UI status kind");
			}

			VisualElement indicator = new VisualElement();
			indicator.name = name;
			indicator.tooltip = localizedDescription;
			indicator.AddToClassList("ui-status-indicator");
			indicator.AddToClassList("layout-row");

			VisualElement icon = new VisualElement();
			icon.name = name + "-icon";
			icon.AddToClassList("ui-status-icon");
			icon.AddToClassList(statusClass);

			Label glyphLabel = new Label(glyph);
			glyphLabel.name = name + StatusIconGlyphSuffix;
			glyphLabel.AddToClassList("ui-status-icon-glyph");
			icon.Add(glyphLabel);

			Label message = new Label(localizedDescription);
			message.name = name + StatTileLabelSuffix;
			message.AddToClassList("ui-status-message");
			message.AddToClassList("text-body");
			message.AddToClassList("text-primary");
			ApplyWrapping(message);

			indicator.Add(icon);
			indicator.Add(message);
			parent.Add(indicator);

			return indicator;
		}

		private static void ApplyWrapping(Label label)
		{
			label.style.flexShrink = 1;
			label.style.minWidth = 0;
			label.style.whiteSpace = WhiteSpace.Normal;
		}

		private static void ValidateParentAndName(VisualElement parent, string name)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("A UI element name is required", nameof(name));
			}
		}
	}
}