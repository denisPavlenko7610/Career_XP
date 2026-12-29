using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class GoalMeterView : VisualElement
	{
		private const int SegmentCount = 10;
		private const int BlockCount = 6;
		private const int HolesShape = 1;
		private const int BlocksShape = 2;
		private const int SlantsShape = 3;
		private const int GemsShape = 4;

		private static readonly CustomStyleProperty<int> ShapeProperty = new CustomStyleProperty<int>("--goal-meter-shape");
		private static readonly CustomStyleProperty<Color> OnProperty = new CustomStyleProperty<Color>("--goal-meter-on");
		private static readonly CustomStyleProperty<Color> OffProperty = new CustomStyleProperty<Color>("--goal-meter-off");

		private readonly float _progress;
		private int _shape;
		private Color _on = Color.white;
		private Color _off = Color.gray;

		public GoalMeterView(float progress)
		{
			_progress = Mathf.Clamp01(progress);
			AddToClassList("goal-meter");
			pickingMode = PickingMode.Ignore;
			RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
			generateVisualContent += Draw;
		}

		public static int GetFilled(float progress, int count)
		{
			if (progress <= 0f)
			{
				return 0;
			}

			return progress >= 1f ? count : Mathf.Clamp(Mathf.FloorToInt(progress * count), 1, count - 1);
		}

		private void OnStyleResolved(CustomStyleResolvedEvent resolved)
		{
			_shape = resolved.customStyle.TryGetValue(ShapeProperty, out int shape) ? shape : 0;
			_on = resolved.customStyle.TryGetValue(OnProperty, out Color on) ? on : Color.white;
			_off = resolved.customStyle.TryGetValue(OffProperty, out Color off) ? off : Color.gray;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			Rect area = contentRect;

			if (area.width <= 0f || area.height <= 0f)
			{
				return;
			}

			Painter2D painter = context.painter2D;

			if (_shape < HolesShape || _shape > GemsShape)
			{
				DrawBar(painter, area, 1f, _off);
				DrawBar(painter, area, _progress, _on);

				return;
			}

			int count = _shape == BlocksShape ? BlockCount : SegmentCount;
			int filled = GetFilled(_progress, count);
			float step = area.width / count;

			for (int index = 0; index < count; index++)
			{
				painter.fillColor = index < filled ? _on : _off;
				DrawSegment(painter, new Rect(area.x + step * index, area.y, step, area.height));
			}
		}

		private void DrawSegment(Painter2D painter, Rect cell)
		{
			switch (_shape)
			{
				case SlantsShape:
					float slant = cell.width * 0.3f;
					DrawQuad(
						painter,
						new Vector2(cell.x + slant, cell.y),
						new Vector2(cell.xMax, cell.y),
						new Vector2(cell.xMax - slant, cell.yMax),
						new Vector2(cell.x, cell.yMax));

					break;
				case GemsShape:
					float half = Mathf.Min(cell.width * 0.42f, cell.height * 0.5f);
					Vector2 center = cell.center;
					DrawQuad(
						painter,
						new Vector2(center.x, cell.y),
						new Vector2(center.x + half, center.y),
						new Vector2(center.x, cell.yMax),
						new Vector2(center.x - half, center.y));

					break;
				default:
					float gap = _shape == HolesShape ? cell.width * 0.4f : 2f;
					DrawQuad(
						painter,
						new Vector2(cell.x, cell.y),
						new Vector2(cell.xMax - gap, cell.y),
						new Vector2(cell.xMax - gap, cell.yMax),
						new Vector2(cell.x, cell.yMax));

					break;
			}
		}

		private static void DrawQuad(Painter2D painter, Vector2 first, Vector2 second, Vector2 third, Vector2 fourth)
		{
			painter.BeginPath();
			painter.MoveTo(first);
			painter.LineTo(second);
			painter.LineTo(third);
			painter.LineTo(fourth);
			painter.ClosePath();
			painter.Fill();
		}

		private static void DrawBar(Painter2D painter, Rect area, float progress, Color color)
		{
			if (progress <= 0f)
			{
				return;
			}

			float radius = area.height * 0.5f;
			float start = area.x + radius;
			painter.strokeColor = color;
			painter.lineWidth = area.height;
			painter.lineCap = LineCap.Round;
			painter.BeginPath();
			painter.MoveTo(new Vector2(start, area.center.y));
			painter.LineTo(new Vector2(Mathf.Max(start + 0.1f, area.x + area.width * progress - radius), area.center.y));
			painter.Stroke();
		}
	}
}
