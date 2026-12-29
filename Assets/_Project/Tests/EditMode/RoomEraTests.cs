using CareerXP.Presentation;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class RoomEraTests
	{
		[TestCase(1969, "mainframe")]
		[TestCase(1976, "mainframe")]
		[TestCase(1977, "home_computer")]
		[TestCase(1989, "home_computer")]
		[TestCase(1990, "early_internet")]
		[TestCase(2000, "web_era")]
		[TestCase(2010, "mobile_cloud")]
		[TestCase(2022, "modern")]
		[TestCase(2035, "near_future")]
		[TestCase(2099, "near_future")]
		[TestCase(2100, "far_future")]
		public void GetId_UsesTheYearsOfTheDesign(int year, string expected)
		{
			Assert.AreEqual(expected, RoomEra.GetId(year));
		}

		[Test]
		public void GetId_WithoutAWorld_IsModern()
		{
			Assert.AreEqual(RoomEra.Default, RoomEra.GetId(null));
		}

		[Test]
		public void Apply_ReplacesThePreviousEra()
		{
			VisualElement element = new VisualElement();
			RoomEra.Apply(element, "mainframe");
			RoomEra.Apply(element, "far_future");

			Assert.IsFalse(element.ClassListContains(RoomEra.ClassPrefix + "mainframe"));
			Assert.IsTrue(element.ClassListContains(RoomEra.ClassPrefix + "far_future"));
		}

		[TestCase(0f, 0)]
		[TestCase(0.01f, 1)]
		[TestCase(0.5f, 5)]
		[TestCase(0.999f, 9)]
		[TestCase(1f, 10)]
		public void GoalMeter_ShowsStartAndEndHonestly(float progress, int expected)
		{
			Assert.AreEqual(expected, GoalMeterView.GetFilled(progress, 10));
		}
	}
}
