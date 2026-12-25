using CareerXP.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace CareerXP.Tests
{
	public sealed class ScreenLayoutTests
	{
		[TestCase(1080f, 2400f, 420f, false)]
		[TestCase(1080f, 1920f, 420f, false)]
		[TestCase(480f, 800f, 240f, false)]
		[TestCase(800f, 1280f, 213f, true)]
		[TestCase(1600f, 2560f, 320f, true)]
		[TestCase(1536f, 2048f, 320f, true)]
		[TestCase(1536f, 2048f, 0f, true)]
		public void IsTablet_UsesShapeAndPhysicalSize(float width, float height, float dpi, bool expected)
		{
			Vector2 screenSize = new Vector2(width, height);

			Assert.AreEqual(expected, ScreenLayout.IsTablet(screenSize, dpi));
			Assert.AreEqual(
				expected ? ScreenLayout.TabletResolution : ScreenLayout.PhoneResolution,
				ScreenLayout.GetReferenceResolution(screenSize, dpi));
		}

		[Test]
		public void GetSafeInsets_ConvertsPixelsToPanelUnits()
		{
			Vector2 screenSize = new Vector2(1170f, 2532f);
			Rect safeArea = new Rect(0f, 60f, 1170f, 2532f - 60f - 90f);

			RectOffset insets = ScreenLayout.GetSafeInsets(safeArea, screenSize, ScreenLayout.PhoneResolution);

			Assert.AreEqual(30, insets.top);
			Assert.AreEqual(20, insets.bottom);
			Assert.AreEqual(0, insets.left);
			Assert.AreEqual(0, insets.right);
		}

		[Test]
		public void GetSafeInsets_IsZeroWithoutAScreen()
		{
			RectOffset insets = ScreenLayout.GetSafeInsets(Rect.zero, Vector2.zero, ScreenLayout.PhoneResolution);

			Assert.AreEqual(0, insets.top + insets.bottom + insets.left + insets.right);
		}
	}
}
