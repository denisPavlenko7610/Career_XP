using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public static class RoomEra
	{
		public const string ClassPrefix = "room-era--";
		public const string Default = "modern";

		private static readonly string[] Ids =
		{
			"mainframe",
			"home_computer",
			"early_internet",
			"web_era",
			"mobile_cloud",
			Default,
			"near_future",
			"far_future"
		};

		private static readonly int[] FirstYears = { int.MinValue, 1977, 1990, 2000, 2010, 2022, 2035, 2100 };

		public static string GetId(int? year)
		{
			if (!year.HasValue)
			{
				return Default;
			}

			int index = Ids.Length - 1;

			while (year.Value < FirstYears[index])
			{
				index--;
			}

			return Ids[index];
		}

		public static void Apply(VisualElement element, string era)
		{
			foreach (string id in Ids)
			{
				element.EnableInClassList(ClassPrefix + id, id == era);
			}
		}
	}
}
