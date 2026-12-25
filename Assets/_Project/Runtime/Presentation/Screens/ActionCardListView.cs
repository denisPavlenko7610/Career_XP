using System;
using System.Collections.Generic;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ActionCardListView
	{
		private readonly VisualElement _root;
		private readonly ILocalizationService _localization;
		private readonly Dictionary<string, ActionCardView> _cards = new Dictionary<string, ActionCardView>();

		public ActionCardListView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = SessionShellView.ActionCardsName;
			_root.AddToClassList("shell-action-cards");
			parent.Add(_root);
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public void Display(GameSessionProjection projection)
		{
			HashSet<string> currentActionIds = new HashSet<string>();

			for (int index = 0; index < projection.Actions.Count; index++)
			{
				ActionQueryResult action = projection.Actions[index];
				string actionId = action.ActionId.Value;
				string localizedName = _localization.Get(action.NameKey);
				currentActionIds.Add(actionId);

				if (!_cards.TryGetValue(actionId, out ActionCardView card))
				{
					card = new ActionCardView(_root, action, localizedName, _localization, OnActionSubmitted);
					_cards.Add(actionId, card);
				}

				card.Refresh(action, localizedName, projection.SessionId, projection.Revision);
			}

			RemoveStaleCards(currentActionIds);
		}

		public void SetBusy(Guid operationId, bool busy)
		{
			foreach (ActionCardView card in _cards.Values)
			{
				card.SetBusy(operationId, busy);
			}
		}

		public void Clear()
		{
			foreach (ActionCardView card in _cards.Values)
			{
				card.Dispose();
			}

			_cards.Clear();
		}

		private void RemoveStaleCards(HashSet<string> currentActionIds)
		{
			List<string> staleActionIds = new List<string>();

			foreach (KeyValuePair<string, ActionCardView> cardEntry in _cards)
			{
				if (!currentActionIds.Contains(cardEntry.Key))
				{
					cardEntry.Value.Dispose();
					staleActionIds.Add(cardEntry.Key);
				}
			}

			foreach (string staleActionId in staleActionIds)
			{
				_cards.Remove(staleActionId);
			}
		}

		private void OnActionSubmitted(PerformActionCommand command)
		{
			ActionSubmitted?.Invoke(command);
		}
	}
}
