using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class MoneyChartView : VisualElement
	{
		private const float LineWidth = 4f;
		private const float EndRadius = 7f;

		private static readonly Color LineColor = new Color(1f, 0.82f, 0.54f);
		private static readonly Color FillColor = new Color(0.9f, 0.69f, 0.42f, 0.18f);

		private readonly List<long> _values = new List<long>();

		public MoneyChartView()
		{
			AddToClassList("money-chart");
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
		}

		public int PointCount
		{
			get { return _values.Count; }
		}

		public void SetValues(IReadOnlyList<long> values)
		{
			_values.Clear();

			if (values != null)
			{
				_values.AddRange(values);
			}

			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			float width = contentRect.width;
			float height = contentRect.height;

			if (_values.Count < 2 || width <= 0f || height <= 0f)
			{
				return;
			}

			long minimum = _values[0];
			long maximum = _values[0];

			foreach (long value in _values)
			{
				minimum = value < minimum ? value : minimum;
				maximum = value > maximum ? value : maximum;
			}

			float range = Mathf.Max(1f, maximum - minimum);
			Vector2[] points = new Vector2[_values.Count];

			for (int index = 0; index < _values.Count; index++)
			{
				float x = EndRadius + (width - EndRadius * 2f) * index / (_values.Count - 1);
				float y = height - EndRadius - (height - EndRadius * 2f) * ((_values[index] - minimum) / range);
				points[index] = new Vector2(x, y);
			}

			Painter2D painter = context.painter2D;
			painter.fillColor = FillColor;
			painter.BeginPath();
			painter.MoveTo(new Vector2(points[0].x, height));

			foreach (Vector2 point in points)
			{
				painter.LineTo(point);
			}

			painter.LineTo(new Vector2(points[points.Length - 1].x, height));
			painter.ClosePath();
			painter.Fill();

			painter.strokeColor = LineColor;
			painter.lineWidth = LineWidth;
			painter.lineJoin = LineJoin.Round;
			painter.lineCap = LineCap.Round;
			painter.BeginPath();
			painter.MoveTo(points[0]);

			for (int index = 1; index < points.Length; index++)
			{
				painter.LineTo(points[index]);
			}

			painter.Stroke();
			painter.fillColor = Color.white;
			painter.BeginPath();
			painter.Arc(points[points.Length - 1], EndRadius, 0f, 360f);
			painter.Fill();
		}
	}
}
