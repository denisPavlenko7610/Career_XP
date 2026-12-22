using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class HouseView : VisualElement
	{
		private const float WindowWidth = 9f;
		private const float WindowHeight = 11f;
		private const float WindowStepX = 19f;
		private const float WindowStepY = 21f;

		private static readonly Color32[] Walls =
		{
			new Color32(176, 103, 79, 255),
			new Color32(141, 93, 87, 255),
			new Color32(63, 127, 130, 255),
			new Color32(217, 154, 78, 255),
			new Color32(109, 102, 153, 255),
			new Color32(79, 123, 166, 255),
			new Color32(168, 100, 89, 255),
			new Color32(201, 169, 124, 255),
			new Color32(211, 193, 160, 255),
			new Color32(191, 163, 122, 255)
		};

		private static readonly float[] Heights = { 0.3f, 0.5f, 0.6f, 0.73f, 0.8f, 0.9f, 1f, 0.55f, 0.6f, 0.76f };
		private static readonly Color32 Roof = new Color32(125, 72, 76, 255);
		private static readonly Color32 LitWindow = new Color32(255, 223, 148, 255);
		private static readonly Color32 DarkWindow = new Color32(43, 61, 94, 255);
		private static readonly Color32 Door = new Color32(43, 29, 36, 255);

		private readonly int _style;

		public HouseView(int index)
		{
			_style = Mathf.Abs(index) % Walls.Length;
			AddToClassList("house");
			pickingMode = PickingMode.Ignore;
			generateVisualContent += Draw;
		}

		private void Draw(MeshGenerationContext context)
		{
			float width = contentRect.width;
			float height = contentRect.height;

			if (width <= 0f || height <= 0f)
			{
				return;
			}

			Painter2D painter = context.painter2D;
			bool isPitched = _style == 0 || _style >= 7;
			float wallTop = height * (1f - Heights[_style]);
			float roofHeight = isPitched ? Mathf.Min(28f, (height - wallTop) * 0.35f) : 0f;

			if (isPitched)
			{
				painter.fillColor = Roof;
				painter.BeginPath();
				painter.MoveTo(new Vector2(0f, wallTop + roofHeight));
				painter.LineTo(new Vector2(width * 0.5f, wallTop));
				painter.LineTo(new Vector2(width, wallTop + roofHeight));
				painter.ClosePath();
				painter.Fill();
			}

			float inset = isPitched ? 5f : 1f;
			float bodyTop = wallTop + roofHeight;
			FillRect(painter, inset, bodyTop, width - inset * 2f, height - bodyTop, Walls[_style]);

			int columns = Mathf.Max(1, Mathf.FloorToInt((width - 14f) / WindowStepX));
			float left = (width - columns * WindowStepX + (WindowStepX - WindowWidth)) * 0.5f;
			int row = 0;

			for (float y = bodyTop + 9f; y + WindowHeight < height - 20f; y += WindowStepY)
			{
				for (int column = 0; column < columns; column++)
				{
					bool isLit = (row * 7 + column * 3 + _style) % 10 < 6;
					FillRect(painter, left + column * WindowStepX, y, WindowWidth, WindowHeight, isLit ? LitWindow : DarkWindow);
				}

				row++;
			}

			FillRect(painter, width * 0.5f - 6f, height - 16f, 12f, 16f, Door);
		}

		private static void FillRect(Painter2D painter, float x, float y, float width, float height, Color color)
		{
			painter.fillColor = color;
			painter.BeginPath();
			painter.MoveTo(new Vector2(x, y));
			painter.LineTo(new Vector2(x + width, y));
			painter.LineTo(new Vector2(x + width, y + height));
			painter.LineTo(new Vector2(x, y + height));
			painter.ClosePath();
			painter.Fill();
		}
	}
}
