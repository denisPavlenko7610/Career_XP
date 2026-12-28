using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomNewsView : VisualElement
	{
		public const string RootName = "room-news";
		public const string OptionPrefix = "room-news-option-";
		public const string TrendPrefix = "room-news-trend-";
		public const string WorkButtonName = "room-news-work";
		public const string ArticlePrefix = "room-news-article-";
		public const string ChoiceName = "room-news-choice";

		private const float TopClearance = 84f;
		private const float DockClearance = 88f;

		private readonly ILocalizationService _localization;
		private readonly Action<WorldChoiceCommand> _choiceSubmitted;
		private readonly Action _workRequested;
		private readonly ScrollView _content;
		private readonly List<Button> _choices = new List<Button>();
		private bool _busy;

		public RoomNewsView(ILocalizationService localization, Action<WorldChoiceCommand> choiceSubmitted, Action workRequested)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_choiceSubmitted = choiceSubmitted ?? throw new ArgumentNullException(nameof(choiceSubmitted));
			_workRequested = workRequested ?? throw new ArgumentNullException(nameof(workRequested));
			name = RootName;
			AddToClassList("room-news");
			_content = new ScrollView(ScrollViewMode.Vertical);
			_content.AddToClassList("room-options");
			_content.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			Add(_content);
			style.display = DisplayStyle.None;
		}

		public bool IsOpen { get; private set; }

		public void Open(WorldProjection world)
		{
			IsOpen = true;
			style.display = DisplayStyle.Flex;
			_content.scrollOffset = Vector2.zero;
			Display(world);
		}

		public void Close()
		{
			IsOpen = false;
			style.display = DisplayStyle.None;
			_choices.Clear();
			_content.Clear();
		}

		public void SetSafeArea(float top, float bottom)
		{
			style.paddingTop = TopClearance + top;
			style.paddingBottom = DockClearance + bottom;
		}

		public void SetBusy(bool isBusy)
		{
			_busy = isBusy;

			foreach (Button choice in _choices)
			{
				choice.SetEnabled(!isBusy);
			}
		}

		public void Display(WorldProjection world)
		{
			if (!IsOpen)
			{
				return;
			}

			if (world == null)
			{
				throw new ArgumentNullException(nameof(world));
			}

			CultureInfo culture = RoomText.GetCulture(_localization.CurrentLocale);
			Vector2 scrollOffset = _content.scrollOffset;
			_choices.Clear();
			_content.Clear();
			AddHeading("room.news.title");

			if (world.Choice != null)
			{
				AddChoice(world.Choice, culture);
			}

			AddHeading("room.news.trends");
			AddTrends(world.Trends, culture);
			AddVacancies(world);
			AddHeading("room.news.feed");

			if (world.News.Count == 0)
			{
				AddText(CreateCard(), null, "room-news-body", _localization.Get("room.news.quiet"));
			}

			foreach (WorldNewsProjection news in world.News)
			{
				AddArticle(news, culture);
			}

			_content.scrollOffset = scrollOffset;
			SetBusy(_busy);
		}

		private void AddChoice(WorldChoiceProjection choice, CultureInfo culture)
		{
			VisualElement card = CreateCard();
			card.name = ChoiceName;
			card.EnableInClassList("room-news-card--choice", !choice.IsResolved);
			AddText(card, null, "room-news-title", _localization.Get(choice.TitleKey));
			AddText(card, null, "room-news-body", _localization.Get(choice.BodyKey));

			if (choice.IsResolved)
			{
				AddText(card, null, "room-news-meta", _localization.Get("room.news.choice.done"));

				return;
			}

			AddText(card, null, "room-news-meta", _localization.Get("room.news.choice.days", choice.DaysLeft));

			for (int index = 0; index < choice.Options.Count; index++)
			{
				AddChoiceOption(card, choice, index, culture);
			}
		}

		private void AddChoiceOption(VisualElement card, WorldChoiceProjection choice, int index, CultureInfo culture)
		{
			WorldChoiceOptionProjection option = choice.Options[index];
			WorldChoiceCommand command = new WorldChoiceCommand(choice.Id, index);
			Button button = RoomElements.CreateButton(card, OptionPrefix + index, "room-news-option", () => Submit(command));
			AddText(button, null, "room-news-option-text", _localization.Get(option.TextKey));
			AddText(button, null, "room-news-option-effect", GetEffect(option.Outcome, culture));

			if (option.IsAvailable)
			{
				_choices.Add(button);

				return;
			}

			button.SetEnabled(false);
			Label reason = AddText(button, null, "room-news-meta", _localization.Get(RoomText.GetReasonKey(option.Failure)));
			reason.AddToClassList("room-news-meta--down");
		}

		private void Submit(WorldChoiceCommand command)
		{
			if (!_busy)
			{
				_choiceSubmitted(command);
			}
		}

		private string GetEffect(WorldChoiceOutcome outcome, CultureInfo culture)
		{
			List<string> effects = new List<string>();

			if (outcome.MoneyMinor != 0)
			{
				effects.Add(GetSign(outcome.MoneyMinor) + RoomText.FormatMoney(Math.Abs(outcome.MoneyMinor), culture));
			}

			if (outcome.Xp != 0)
			{
				effects.Add("+" + _localization.Get("room.xp", outcome.Xp.ToString("N0", culture)));
			}

			AddEffect(effects, "profile.energy", outcome.Energy, culture);
			AddEffect(effects, "room.goal.karma", outcome.Karma, culture);

			return effects.Count == 0 ? _localization.Get("room.news.no_effect") : string.Join(" · ", effects);
		}

		private void AddEffect(List<string> effects, string nameKey, int value, CultureInfo culture)
		{
			if (value != 0)
			{
				string amount = GetSign(value) + Math.Abs(value).ToString("N0", culture);
				effects.Add(_localization.Get("room.news.effect", _localization.Get(nameKey), amount));
			}
		}

		private void AddTrends(IReadOnlyList<WorldTrendProjection> trends, CultureInfo culture)
		{
			VisualElement grid = RoomElements.CreateElement(_content.contentContainer, "room-news-trends");

			foreach (WorldTrendProjection trend in trends)
			{
				VisualElement tile = RoomElements.CreateElement(grid, "room-news-trend");
				AddText(tile, null, "room-news-body", _localization.Get(GetTopicKey(trend.Topic)));
				string valueName = TrendPrefix + trend.Topic.ToString().ToLowerInvariant();
				Label value = AddText(tile, valueName, "room-news-title", RoomText.FormatDemand(trend.DemandBps, culture));
				SetDemandClass(value, trend.DemandBps);
			}

			AddText(_content.contentContainer, null, "room-news-body", _localization.Get("room.news.trends.hint"));
		}

		private void AddVacancies(WorldProjection world)
		{
			AddHeading("room.news.vacancies");
			VisualElement card = CreateCard();

			foreach (string nameKey in world.VacancyNameKeys)
			{
				AddText(card, null, "room-news-title", _localization.Get(nameKey));
			}

			AddText(card, null, "room-news-meta", _localization.Get("room.news.vacancies.days", world.VacancyDaysLeft));
			Button work = RoomElements.CreateButton(card, WorkButtonName, "room-news-option", _workRequested);
			AddText(work, null, "room-news-option-text", _localization.Get("room.news.go"));
		}

		private void AddArticle(WorldNewsProjection news, CultureInfo culture)
		{
			VisualElement card = CreateCard();
			card.name = ArticlePrefix + news.Id.Value + "-" + news.Day.ToString(CultureInfo.InvariantCulture);
			string kind = _localization.Get("world.kind." + news.Kind.ToString().ToLowerInvariant());
			AddText(card, null, "room-news-meta", news.Year.ToString(CultureInfo.InvariantCulture) + " · " + kind);
			AddText(card, null, "room-news-title", _localization.Get(news.TitleKey));
			AddText(card, null, "room-news-body", _localization.Get(news.BodyKey));

			if (news.IsActive)
			{
				string demand = RoomText.FormatDemand(news.DemandBps, culture);
				Label effect = AddText(
					card,
					null,
					"room-news-meta",
					_localization.Get("room.news.effect", _localization.Get(GetTopicKey(news.Topic)), demand));
				SetDemandClass(effect, news.DemandBps);
			}
		}

		private void AddHeading(string key)
		{
			AddText(_content.contentContainer, null, "room-news-heading", _localization.Get(key));
		}

		private VisualElement CreateCard()
		{
			return RoomElements.CreateElement(_content.contentContainer, "room-news-card");
		}

		private static Label AddText(VisualElement parent, string name, string className, string text)
		{
			Label label = RoomElements.CreateLabel(parent, name, className);
			label.text = text;

			return label;
		}

		private static void SetDemandClass(Label label, int demandBps)
		{
			label.EnableInClassList("room-news-meta--up", demandBps > RewardCalculator.NeutralMultiplierBps);
			label.EnableInClassList("room-news-meta--down", demandBps < RewardCalculator.NeutralMultiplierBps);
		}

		private static string GetTopicKey(WorldTopic topic)
		{
			return "world.topic." + topic.ToString().ToLowerInvariant();
		}

		private static string GetSign(long value)
		{
			return value < 0 ? "−" : "+";
		}
	}
}
