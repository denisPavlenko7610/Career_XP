using System;
using System.Collections.Generic;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomDockView : VisualElement
	{
		public const string RootName = "room-dock";
		public const string HomeButtonName = "room-dock-home";
		public const string WorkButtonName = "room-dock-work";
		public const string StudyButtonName = "room-dock-study";
		public const string PcButtonName = "room-dock-pc";
		public const string LifeButtonName = "room-dock-life";
		public const string CityButtonName = "room-dock-city";

		private readonly ILocalizationService _localization;
		private readonly Action<RoomSection> _selected;
		private readonly Dictionary<RoomSection, Button> _buttons = new Dictionary<RoomSection, Button>();
		private readonly Dictionary<RoomSection, VisualElement> _badges = new Dictionary<RoomSection, VisualElement>();
		private readonly Dictionary<Label, string> _labels = new Dictionary<Label, string>();

		public RoomDockView(ILocalizationService localization, Action<RoomSection> selected)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_selected = selected ?? throw new ArgumentNullException(nameof(selected));
			name = RootName;
			AddToClassList("room-dock");
			AddSection(RoomSection.Home, HomeButtonName, "home", "room.title");
			AddSection(RoomSection.Work, WorkButtonName, "work", "room.work");
			AddSection(RoomSection.Study, StudyButtonName, "study", "room.study");
			AddSection(RoomSection.Pc, PcButtonName, "pc", "room.pc");
			AddSection(RoomSection.Life, LifeButtonName, "food", "room.life");
			AddSection(RoomSection.City, CityButtonName, "city", "room.city");
			Select(RoomSection.Home);
			RefreshLocalizedText();
		}

		public IEnumerable<RoomSection> Sections
		{
			get { return _buttons.Keys; }
		}

		public void Select(RoomSection section)
		{
			foreach (KeyValuePair<RoomSection, Button> button in _buttons)
			{
				button.Value.EnableInClassList("room-dock-button--selected", button.Key == section);
			}
		}

		public void SetBadge(RoomSection section, bool isShown)
		{
			_badges[section].style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public void RefreshLocalizedText()
		{
			foreach (KeyValuePair<Label, string> label in _labels)
			{
				label.Key.text = _localization.Get(label.Value);
			}
		}

		private void AddSection(RoomSection section, string buttonName, string icon, string key)
		{
			Button button = RoomElements.CreateButton(this, buttonName, "room-dock-button", () => _selected(section));
			RoomElements.AddIcon(button, icon);
			Label label = RoomElements.CreateLabel(button, buttonName + "-label", "room-dock-label");
			VisualElement badge = RoomElements.CreateElement(button, "room-dock-badge");
			badge.name = buttonName + "-badge";
			badge.style.display = DisplayStyle.None;
			_buttons.Add(section, button);
			_badges.Add(section, badge);
			_labels.Add(label, key);
		}
	}
}
