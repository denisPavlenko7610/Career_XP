using System;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ActivityProgressView : IDisposable
	{
		public const string RootName = "activity-progress";
		public const string TitleName = "activity-progress-title";
		public const string DurationName = "activity-progress-duration";
		public const string FillName = "activity-progress-fill";

		private readonly ActivityRunner _activities;
		private readonly ILocalizationService _localization;
		private readonly Label _title;
		private readonly Label _duration;
		private readonly VisualElement _fill;

		public ActivityProgressView(VisualElement parent, ActivityRunner activities, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_activities = activities ?? throw new ArgumentNullException(nameof(activities));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			Root = new VisualElement();
			Root.name = RootName;
			Root.AddToClassList("activity-progress");
			VisualElement row = new VisualElement();
			row.AddToClassList("activity-progress-row");
			_title = new Label();
			_title.name = TitleName;
			_title.AddToClassList("activity-progress-title");
			_duration = new Label();
			_duration.name = DurationName;
			_duration.AddToClassList("activity-progress-duration");
			VisualElement track = new VisualElement();
			track.AddToClassList("activity-progress-track");
			_fill = new VisualElement();
			_fill.name = FillName;
			_fill.AddToClassList("activity-progress-fill");
			row.Add(_title);
			row.Add(_duration);
			track.Add(_fill);
			Root.Add(row);
			Root.Add(track);
			parent.Add(Root);
			_activities.StateChanged += OnStateChanged;
			_localization.LocaleChanged += OnLocaleChanged;
			OnStateChanged();
		}

		public VisualElement Root { get; }

		public void RefreshProgress()
		{
			_fill.style.width = Length.Percent((float)(100d * _activities.Progress));
		}

		public void Dispose()
		{
			_activities.StateChanged -= OnStateChanged;
			_localization.LocaleChanged -= OnLocaleChanged;
			Root.RemoveFromHierarchy();
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			RefreshText();
		}

		private void OnStateChanged()
		{
			Root.style.display = _activities.IsRunning ? DisplayStyle.Flex : DisplayStyle.None;
			RefreshText();
			RefreshProgress();
		}

		private void RefreshText()
		{
			if (!_activities.IsRunning)
			{
				return;
			}

			_title.text = _localization.Get(_activities.NameKey);
			_duration.text = RoomText.FormatDuration(_localization, _activities.GameMinutes);
		}
	}
}
