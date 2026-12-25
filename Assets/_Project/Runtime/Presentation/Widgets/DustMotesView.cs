using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class DustMotesView : AnimatedElement
	{
		private const int MoteCount = 12;

		private readonly VisualElement[] _motes = new VisualElement[MoteCount];

		public DustMotesView()
		{
			AddToClassList("room-motes");
			pickingMode = PickingMode.Ignore;

			for (int index = 0; index < MoteCount; index++)
			{
				_motes[index] = RoomLayers.Add(this, "room-mote");
				_motes[index].usageHints = UsageHints.DynamicTransform;
				_motes[index].style.left = Length.Percent(Mathf.Repeat(7f + 37f * index, 96f));
				_motes[index].style.top = Length.Percent(25f + Mathf.Repeat(23f * index, 65f));
			}

			ShowStill();
		}

		protected override void Animate(float time, float elapsed)
		{
			for (int index = 0; index < MoteCount; index++)
			{
				float progress = Mathf.Repeat(time / (9f + index % 4) + 0.37f * index, 1f);
				_motes[index].style.translate = new Translate(14f * Mathf.Sin(progress * 5f + index), -70f * progress);
				_motes[index].style.opacity = 0.5f * Mathf.Sin(progress * Mathf.PI);
			}
		}

		protected override void ShowStill()
		{
			foreach (VisualElement mote in _motes)
			{
				mote.style.opacity = 0f;
			}
		}
	}
}
