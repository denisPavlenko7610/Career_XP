using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomCardView : VisualElement
	{
		private readonly VisualElement _card;
		private readonly VisualElement _art;
		private readonly VisualElement _facts;
		private readonly VisualElement _footer;

		public RoomCardView(string cardName, string picture, string title)
		{
			name = cardName + "-row";
			AddToClassList("room-card-cell");
			pickingMode = PickingMode.Ignore;
			_card = RoomElements.CreateElement(this, "room-card");
			_art = RoomElements.CreateElement(_card, "room-card-art");
			RoomElements.CreateElement(_art, "room-card-picture").AddToClassList("room-item--" + picture);
			RoomElements.CreateLabel(_card, cardName + "-title", "room-card-title").text = title;
			_facts = RoomElements.CreateElement(_card, "room-card-facts");
			_footer = RoomElements.CreateElement(_card, "room-card-footer");
		}

		public void SetState(bool isAvailable, bool isOwned)
		{
			_card.EnableInClassList("room-card--locked", !isAvailable && !isOwned);
			_card.EnableInClassList("room-card--owned", isOwned);

			if (!isAvailable || isOwned)
			{
				VisualElement mark = RoomElements.CreateElement(_art, "room-card-mark");
				RoomElements.AddIcon(mark, isOwned ? "check" : "lock");
			}
		}

		public void SetTier(int tier)
		{
			_card.AddToClassList("room-card--tier-" + tier);
			VisualElement pips = RoomElements.CreateElement(_art, "room-card-pips");

			for (int index = 0; index < tier; index++)
			{
				RoomElements.CreateElement(pips, "room-card-pip");
			}
		}

		public void SetBadge(RoomOptionFact badge, string badgeName = null)
		{
			if (badge == null)
			{
				throw new ArgumentNullException(nameof(badge));
			}

			VisualElement chip = RoomElements.CreateElement(_art, "room-card-badge");

			if (badge.Icon != null)
			{
				RoomElements.AddIcon(chip, badge.Icon);
			}

			RoomElements.CreateLabel(chip, badgeName, "room-card-badge-text").text = badge.Text;
		}

		public void AddFact(RoomOptionFact fact, string factName = null)
		{
			RoomElements.AddFact(_facts, fact, factName);
		}

		public void SetPrice(string price, string priceName = null)
		{
			RoomElements.CreateLabel(_footer, priceName, "room-card-price").text = price;
		}

		public void SetProgress(float progress)
		{
			VisualElement track = RoomElements.CreateElement(_footer, "room-option-track");
			VisualElement fill = RoomElements.CreateElement(track, "room-goal-fill");
			fill.style.width = Length.Percent(100f * Mathf.Clamp01(progress));
		}

		public void SetReason(string reasonName, string reason)
		{
			RoomElements.CreateLabel(_footer, reasonName, "room-card-reason").text = reason;
		}

		public Button AddAction(string actionName, string text, Action clicked)
		{
			Button action = RoomElements.CreateButton(_footer, actionName, "room-option-action", clicked);
			action.AddToClassList("room-card-action");
			action.text = text;

			return action;
		}
	}
}
