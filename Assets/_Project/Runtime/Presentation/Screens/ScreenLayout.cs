using UnityEngine;

namespace CareerXP.Presentation
{
	public static class ScreenLayout
	{
		public static readonly Vector2Int PhoneResolution = new Vector2Int(390, 640);
		public static readonly Vector2Int TabletResolution = new Vector2Int(600, 960);

		private const float TabletAspect = 0.6f;
		private const float TabletShortestSide = 560f;
		private const float BaselineDpi = 160f;

		public static bool IsTablet(Vector2 screenSize, float dpi)
		{
			float shortest = Mathf.Min(screenSize.x, screenSize.y);
			float longest = Mathf.Max(screenSize.x, screenSize.y);

			if (longest <= 0f || shortest / longest < TabletAspect)
			{
				return false;
			}

			return dpi <= 0f || shortest * BaselineDpi / dpi >= TabletShortestSide;
		}

		public static Vector2Int GetReferenceResolution(Vector2 screenSize, float dpi)
		{
			return IsTablet(screenSize, dpi) ? TabletResolution : PhoneResolution;
		}

		public static RectOffset GetSafeInsets(Rect safeArea, Vector2 screenSize, Vector2Int referenceResolution)
		{
			float scale = Mathf.Min(screenSize.x / referenceResolution.x, screenSize.y / referenceResolution.y);

			if (scale <= 0f)
			{
				return new RectOffset();
			}

			return new RectOffset(
				ToPanel(safeArea.xMin, scale),
				ToPanel(screenSize.x - safeArea.xMax, scale),
				ToPanel(screenSize.y - safeArea.yMax, scale),
				ToPanel(safeArea.yMin, scale));
		}

		private static int ToPanel(float pixels, float scale)
		{
			return Mathf.Max(0, Mathf.CeilToInt(pixels / scale));
		}
	}
}
