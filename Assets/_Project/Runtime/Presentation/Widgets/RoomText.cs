using System;
using System.Globalization;
using RD.Localization;

namespace CareerXP.Presentation
{
	internal static class RoomText
	{
		private const long WholeDollarsFromMinor = 10000;

		public static string GetReasonKey(RequirementFailure failure)
		{
			switch (failure)
			{
				case RequirementFailure.EnergyTooLow:
					return "room.need.energy";
				case RequirementFailure.SatietyTooLow:
					return "room.need.food";
				case RequirementFailure.SatietyTooHigh:
					return "room.need.hunger";
				case RequirementFailure.NotEnoughMoney:
					return "room.need.money";
				case RequirementFailure.RankTooLow:
					return "room.need.rank";
				case RequirementFailure.PcRatingTooLow:
					return "room.need.pc";
				case RequirementFailure.SoftwareMissing:
					return "room.need.software";
				case RequirementFailure.CourseMissing:
					return "room.need.course";
				case RequirementFailure.KarmaTooLow:
					return "room.need.karma";
				case RequirementFailure.TournamentWinsTooLow:
					return "room.need.tournament";
				case RequirementFailure.XpTooLow:
					return "room.need.xp";
				default:
					return "action.card.locked.unknown";
			}
		}

		public static string FormatDuration(ILocalizationService localization, int minutes)
		{
			int hours = minutes / GameCalendar.MinutesPerHour;
			int rest = minutes % GameCalendar.MinutesPerHour;

			if (hours == 0)
			{
				return localization.Get("room.duration.minutes", rest);
			}

			return rest == 0
				? localization.Get("room.duration.hours", hours)
				: localization.Get("room.duration.both", hours, rest);
		}

		public static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyPositivePattern = 0;
			numberFormat.CurrencyNegativePattern = 1;

			if (Math.Abs(minorUnits) >= WholeDollarsFromMinor)
			{
				minorUnits -= minorUnits % 100;
			}

			return (minorUnits / 100m).ToString(minorUnits % 100 == 0 ? "C0" : "C2", numberFormat);
		}

		public static string FormatPrice(long minorUnits, CultureInfo culture)
		{
			long remainder = minorUnits % 100;
			bool isRoundedUp = minorUnits >= WholeDollarsFromMinor && remainder > 0;

			return FormatMoney(isRoundedUp ? minorUnits + 100 - remainder : minorUnits, culture);
		}

		public static string FormatPercent(int basisPoints, CultureInfo culture)
		{
			return (basisPoints / 100m).ToString("0.##", culture) + "%";
		}

		public static string FormatDemand(int demandBps, CultureInfo culture)
		{
			int delta = demandBps - RewardCalculator.NeutralMultiplierBps;
			string sign = delta < 0 ? "−" : "+";

			return delta == 0 ? "0%" : sign + (Math.Abs(delta) / 100m).ToString("0.#", culture) + "%";
		}

		public static CultureInfo GetCulture(string locale)
		{
			switch (locale)
			{
				case "uk":
					return CultureInfo.GetCultureInfo("uk-UA");
				case "ru":
					return CultureInfo.GetCultureInfo("ru-RU");
				default:
					return CultureInfo.GetCultureInfo("en-US");
			}
		}
	}
}
