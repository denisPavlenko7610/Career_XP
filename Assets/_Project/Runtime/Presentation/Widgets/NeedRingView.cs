using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class NeedRingView : VisualElement
	{
		private const float LineWidth = 5f;
		private const int LowValue = 25;

		private static readonly CustomStyleProperty<Color> TrackProperty = new CustomStyleProperty<Color>("--need-ring-track");
		private static readonly CustomStyleProperty<Color> LowProperty = new CustomStyleProperty<Color>("--need-ring-low");
		private static readonly CustomStyleProperty<Color> ColorProperty = new CustomStyleProperty<Color>("--need-ring-color");

		private Color _color = Color.white;
		private Color _track = Color.gray;
		private Color _low = Color.red;
		private int _value;

		public NeedRingView(string need)
		{
			AddToClassList("need-ring");
			AddToClassList("need-ring--" + need);
			pickingMode = PickingMode.Ignore;
			RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
			generateVisualContent += Draw;
		}

		public void SetValue(int value)
		{
			_value = Mathf.Clamp(value, 0, 100);
			MarkDirtyRepaint();
		}

		private void OnStyleResolved(CustomStyleResolvedEvent resolved)
		{
			_color = resolved.customStyle.TryGetValue(ColorProperty, out Color color) ? color : Color.white;
			_track = resolved.customStyle.TryGetValue(TrackProperty, out Color track) ? track : Color.gray;
			_low = resolved.customStyle.TryGetValue(LowProperty, out Color low) ? low : Color.red;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			float size = Mathf.Min(contentRect.width, contentRect.height);

			if (size <= LineWidth * 2f)
			{
				return;
			}

			Vector2 center = contentRect.center;
			float radius = (size - LineWidth) * 0.5f;
			Painter2D painter = context.painter2D;
			painter.lineWidth = LineWidth;
			painter.lineCap = LineCap.Round;
			painter.strokeColor = _track;
			painter.BeginPath();
			painter.Arc(center, radius, 0f, 360f);
			painter.Stroke();

			if (_value == 0)
			{
				return;
			}

			painter.strokeColor = _value < LowValue ? _low : _color;
			painter.BeginPath();
			painter.Arc(center, radius, -90f, -90f + 3.6f * _value);
			painter.Stroke();
		}
	}
}
