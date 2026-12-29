using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomGoalView : VisualElement
	{
		public const string HeaderName = "room-goal";
		public const string ValueName = "room-goal-value";
		public const string StepPrefix = "room-goal-step-";

		private readonly ILocalizationService _localization;
		private readonly Action<RoomGoalStepKind> _stepSelected;
		private readonly VisualElement _header;
		private readonly Label _title;
		private readonly Label _value;
		private readonly VisualElement _steps;

		public RoomGoalView(
			ILocalizationService localization,
			VisualElement headerParent,
			Action headerSelected,
			Action<RoomGoalStepKind> stepSelected)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_stepSelected = stepSelected ?? throw new ArgumentNullException(nameof(stepSelected));
			AddToClassList("room-goal-panel");
			_header = RoomElements.CreateButton(headerParent, HeaderName, "room-goal", headerSelected);
			_title = RoomElements.CreateLabel(_header, "room-goal-title", "room-goal-title");
			_value = RoomElements.CreateLabel(_header, ValueName, "room-goal-value");
			_steps = RoomElements.CreateElement(this, "room-goal-steps");
		}

		public static string StepName(RoomGoalStepKind kind)
		{
			return StepPrefix + kind.ToString().ToLowerInvariant();
		}

		public void Display(GameSessionProjection projection, CultureInfo culture)
		{
			CareerWorkProjection career = projection.CareerWork;
			CareerRankProjection next = career?.NextRank;
			_steps.Clear();
			style.display = next == null ? DisplayStyle.None : DisplayStyle.Flex;
			_header.EnableInClassList("room-goal--ready", next != null && next.IsAvailable);

			if (next == null)
			{
				_title.text = career == null ? string.Empty : _localization.Get(career.CurrentRank.NameKey);
				_value.text = string.Empty;

				return;
			}

			IReadOnlyList<RoomGoalStep> steps = RoomGoalBuilder.GetSteps(projection);
			int completed = 0;

			foreach (RoomGoalStep step in steps)
			{
				completed += step.IsDone ? 1 : 0;
			}

			_title.text = _localization.Get(next.IsAvailable ? "room.promote" : "room.goal", _localization.Get(next.NameKey));
			_value.text = next.IsAvailable
				? _localization.Get("room.goal.ready")
				: _localization.Get("room.goal.count", completed, steps.Count);

			foreach (RoomGoalStep step in RoomGoalBuilder.GetVisibleSteps(steps))
			{
				AddStep(step, culture);
			}
		}

		private void AddStep(RoomGoalStep step, CultureInfo culture)
		{
			Button button = RoomElements.CreateButton(_steps, StepName(step.Kind), "room-goal-step", () => _stepSelected(step.Kind));
			button.EnableInClassList("room-goal-step--done", step.IsDone);
			RoomElements.CreateLabel(button, button.name + "-title", "room-goal-step-title").text = _localization.Get(GetTitleKey(step.Kind));
			RoomElements.CreateLabel(button, button.name + "-value", "room-goal-step-value").text = GetValue(step, culture);
			button.Add(new GoalMeterView(step.Progress));
		}

		private string GetValue(RoomGoalStep step, CultureInfo culture)
		{
			if (step.IsDone)
			{
				return _localization.Get("room.goal.done");
			}

			return step.Kind == RoomGoalStepKind.Course
				? _localization.Get("room.goal.percent", step.Current)
				: _localization.Get("room.goal.value", step.Current.ToString("N0", culture), step.Required.ToString("N0", culture));
		}

		private static string GetTitleKey(RoomGoalStepKind kind)
		{
			switch (kind)
			{
				case RoomGoalStepKind.Course:
					return "room.goal.course";
				case RoomGoalStepKind.PcRating:
					return "room.goal.pc";
				case RoomGoalStepKind.Tournament:
					return "room.goal.tournament";
				case RoomGoalStepKind.Karma:
					return "room.goal.karma";
				default:
					return "room.goal.xp";
			}
		}
	}
}
