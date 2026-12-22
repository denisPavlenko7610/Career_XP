using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class NeedRingView : VisualElement
	{
		private const float LineWidth = 5f;
		private const int LowValue = 25;

		private static readonly Color TrackColor = new Color32(43, 55, 94, 255);
		private static readonly Color LowColor = new Color32(240, 164, 154, 255);

		private readonly Color _color;
		private int _value;

		public NeedRingView(Color color)
		{
			_color = color;
			AddToClassList("need-ring");
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
		}

		public void SetValue(int value)
		{
			_value = Mathf.Clamp(value, 0, 100);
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
			painter.strokeColor = TrackColor;
			painter.BeginPath();
			painter.Arc(center, radius, 0f, 360f);
			painter.Stroke();

			if (_value == 0)
			{
				return;
			}

			painter.strokeColor = _value < LowValue ? LowColor : _color;
			painter.BeginPath();
			painter.Arc(center, radius, -90f, -90f + 3.6f * _value);
			painter.Stroke();
		}
	}
}
