using System;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	internal static class RoomElements
	{
		public static VisualElement CreateElement(VisualElement parent, string className)
		{
			VisualElement element = new VisualElement();
			element.AddToClassList(className);
			element.pickingMode = PickingMode.Ignore;
			parent.Add(element);

			return element;
		}

		public static Button CreateButton(VisualElement parent, string name, string className, Action clicked)
		{
			Button button = new Button(clicked);
			button.name = name;
			button.AddToClassList(className);
			parent.Add(button);

			return button;
		}

		public static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			label.pickingMode = PickingMode.Ignore;
			parent.Add(label);

			return label;
		}

		public static void AddFact(VisualElement parent, RoomOptionFact fact, string name = null)
		{
			VisualElement element = CreateElement(parent, "room-fact");
			element.EnableInClassList("room-fact--gain", fact.IsGain);

			if (fact.Icon != null)
			{
				AddIcon(element, fact.Icon);
			}

			CreateLabel(element, name, "room-fact-text").text = fact.Text;
		}

		public static void AddIcon(VisualElement parent, string icon)
		{
			VisualElement element = CreateElement(parent, "room-icon");
			element.AddToClassList("room-icon--" + icon);
		}
	}
}
