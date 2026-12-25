using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public abstract class AnimatedElement : VisualElement
	{
		private const long FrameMilliseconds = 33;
		private const float MaximumStepSeconds = 0.1f;

		private float _time;

		protected AnimatedElement()
		{
			schedule.Execute(OnFrame).Every(FrameMilliseconds);
		}

		public bool IsMotionEnabled { get; private set; } = true;

		public void SetMotionEnabled(bool enabled)
		{
			if (IsMotionEnabled == enabled)
			{
				return;
			}

			IsMotionEnabled = enabled;

			if (!enabled)
			{
				ShowStill();
			}
		}

		protected abstract void Animate(float time, float elapsed);

		protected abstract void ShowStill();

		private void OnFrame(TimerState timer)
		{
			if (!IsMotionEnabled || !IsShown())
			{
				return;
			}

			float elapsed = Mathf.Min(timer.deltaTime / 1000f, MaximumStepSeconds);
			_time += elapsed;
			Animate(_time, elapsed);
		}

		private bool IsShown()
		{
			for (VisualElement element = this; element != null; element = element.hierarchy.parent)
			{
				if (element.resolvedStyle.display == DisplayStyle.None)
				{
					return false;
				}
			}

			return true;
		}
	}
}
