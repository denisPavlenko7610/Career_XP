using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ProgramPreviewView : VisualElement
	{
		private const int StyleCount = 5;
		private const float DesignWidth = 320f;
		private const float DesignHeight = 200f;

		private static readonly Color32 Window = new Color32(14, 24, 43, 255);
		private static readonly Color32 TitleBar = new Color32(42, 57, 84, 255);
		private static readonly Color32 Pane = new Color32(27, 41, 71, 255);
		private static readonly Color32 Amber = new Color32(243, 189, 118, 255);
		private static readonly Color32 Green = new Color32(169, 226, 178, 255);
		private static readonly Color32 Blue = new Color32(123, 170, 232, 255);
		private static readonly Color32 Rose = new Color32(232, 148, 148, 255);
		private static readonly Color32 Violet = new Color32(177, 155, 230, 255);
		private static readonly Color32 Text = new Color32(205, 213, 227, 255);

		private int _style;
		private float _scaleX;
		private float _scaleY;

		public ProgramPreviewView()
		{
			AddToClassList("program-preview");
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
		}

		public void SetStyleIndex(int index)
		{
			_style = Mathf.Abs(index) % StyleCount;
			MarkDirtyRepaint();
		}

		private void Draw(MeshGenerationContext context)
		{
			float width = contentRect.width;
			float height = contentRect.height;

			if (width <= 0f || height <= 0f)
			{
				return;
			}

			_scaleX = width / DesignWidth;
			_scaleY = height / DesignHeight;
			Painter2D painter = context.painter2D;
			Fill(painter, 0f, 0f, DesignWidth, DesignHeight, Window);
			Fill(painter, 0f, 0f, DesignWidth, 20f, TitleBar);
			Fill(painter, 9f, 7f, 6f, 6f, Rose);
			Fill(painter, 19f, 7f, 6f, 6f, Amber);
			Fill(painter, 29f, 7f, 6f, 6f, Green);

			switch (_style)
			{
				case 0:
					DrawCode(painter);

					break;
				case 1:
					DrawEditor(painter);

					break;
				case 2:
					DrawTests(painter);

					break;
				case 3:
					DrawGraphics(painter);

					break;
				default:
					DrawServer(painter);

					break;
			}
		}

		private void DrawCode(Painter2D painter)
		{
			Fill(painter, 0f, 20f, 70f, 180f, Pane);

			for (int row = 0; row < 8; row++)
			{
				float y = 32f + row * 20f;
				float indent = (row % 3) * 18f;
				Color32 color = row % 4 == 0 ? Violet : row % 4 == 1 ? Blue : row % 4 == 2 ? Green : Amber;
				Fill(painter, 12f, y, 44f, 6f, TitleBar);
				Fill(painter, 82f + indent, y, 46f, 7f, color);
				Fill(painter, 134f + indent, y, 40f + (row * 37f) % 90f, 7f, Text);
			}
		}

		private void DrawEditor(Painter2D painter)
		{
			Fill(painter, 40f, 34f, 240f, 166f, Pane);
			Fill(painter, 60f, 50f, 130f, 12f, Amber);

			for (int row = 0; row < 7; row++)
			{
				Fill(painter, 60f, 76f + row * 16f, row % 3 == 2 ? 120f : 200f, 6f, Text);
			}
		}

		private void DrawTests(Painter2D painter)
		{
			for (int row = 0; row < 5; row++)
			{
				float y = 34f + row * 32f;
				Color32 state = row == 3 ? Rose : Green;
				Fill(painter, 16f, y, 288f, 24f, Pane);
				Fill(painter, 24f, y + 6f, 12f, 12f, state);
				Fill(painter, 46f, y + 9f, 90f + (row * 53f) % 100f, 6f, Text);
				Fill(painter, 262f, y + 9f, 30f, 6f, state);
			}
		}

		private void DrawGraphics(Painter2D painter)
		{
			Fill(painter, 0f, 20f, 36f, 180f, Pane);

			for (int tool = 0; tool < 5; tool++)
			{
				Fill(painter, 10f, 32f + tool * 26f, 16f, 16f, tool == 1 ? Amber : TitleBar);
			}

			Fill(painter, 52f, 36f, 250f, 148f, Pane);
			Fill(painter, 74f, 62f, 70f, 70f, Blue);

			painter.fillColor = Amber;
			painter.BeginPath();
			painter.Arc(Point(194f, 104f), 36f * Mathf.Min(_scaleX, _scaleY), 0f, 360f);
			painter.Fill();

			painter.fillColor = Green;
			painter.BeginPath();
			painter.MoveTo(Point(222f, 164f));
			painter.LineTo(Point(258f, 92f));
			painter.LineTo(Point(292f, 164f));
			painter.ClosePath();
			painter.Fill();
		}

		private void DrawServer(Painter2D painter)
		{
			for (int rack = 0; rack < 3; rack++)
			{
				float x = 24f + rack * 98f;
				Fill(painter, x, 34f, 78f, 152f, Pane);

				for (int unit = 0; unit < 6; unit++)
				{
					float y = 42f + unit * 24f;
					Fill(painter, x + 8f, y, 62f, 16f, TitleBar);
					Fill(painter, x + 14f, y + 5f, 6f, 6f, (rack + unit) % 5 == 0 ? Amber : Green);
					Fill(painter, x + 30f, y + 7f, 34f, 3f, Blue);
				}
			}
		}

		private Vector2 Point(float x, float y)
		{
			return new Vector2(x * _scaleX, y * _scaleY);
		}

		private void Fill(Painter2D painter, float x, float y, float width, float height, Color color)
		{
			painter.fillColor = color;
			painter.BeginPath();
			painter.MoveTo(Point(x, y));
			painter.LineTo(Point(x + width, y));
			painter.LineTo(Point(x + width, y + height));
			painter.LineTo(Point(x, y + height));
			painter.ClosePath();
			painter.Fill();
		}
	}
}
