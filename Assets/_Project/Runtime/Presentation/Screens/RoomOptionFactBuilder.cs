using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;

namespace CareerXP.Presentation
{
	public static class RoomOptionFactBuilder
	{
		public static RoomOptionFact GetBadge(ILocalizationService localization, RoomOption option, CultureInfo culture)
		{
			switch (option.Kind)
			{
				case RoomOptionKind.Food when option.SatietyDelta > 0:
					return new RoomOptionFact("food", "+" + option.SatietyDelta.ToString("N0", culture), true);
				case RoomOptionKind.Rest when option.EnergyDelta > 0:
					return new RoomOptionFact("energy", "+" + option.EnergyDelta.ToString("N0", culture), true);
				case RoomOptionKind.Course when option.Xp > 0:
				case RoomOptionKind.CourseBuy when option.Xp > 0:
					return new RoomOptionFact(null, localization.Get("room.xp", option.Xp.ToString("N0", culture)), true);
				case RoomOptionKind.Part when option.RatingAfter > option.RatingBefore:
					return new RoomOptionFact("pc", "+" + (option.RatingAfter - option.RatingBefore).ToString("N0", culture), true);
				case RoomOptionKind.Goods:
				case RoomOptionKind.Housing when option.EffectBps > 0:
				case RoomOptionKind.HousingSale when option.EffectBps > 0:
					return new RoomOptionFact("rest", "+" + RoomText.FormatPercent(option.EffectBps, culture), true);
				case RoomOptionKind.Transport when option.EffectBps > 0:
				case RoomOptionKind.TransportSale when option.EffectBps > 0:
					return new RoomOptionFact("clock", "−" + RoomText.FormatPercent(option.EffectBps, culture), true);
				case RoomOptionKind.Business:
				case RoomOptionKind.BusinessUpgrade:
					return new RoomOptionFact(
						null,
						localization.Get("room.per_minute", GetSigned(option.MonthlyMinor, culture)),
						option.MonthlyMinor > 0);
				case RoomOptionKind.Tournament:
					return new RoomOptionFact("trophy", RoomText.FormatMoney(option.MoneyDeltaMinor, culture), true);
				default:
					return null;
			}
		}

		public static IReadOnlyList<RoomOptionFact> GetCardFacts(ILocalizationService localization, RoomOption option, CultureInfo culture)
		{
			List<RoomOptionFact> facts = new List<RoomOptionFact>();

			switch (option.Kind)
			{
				case RoomOptionKind.Part when option.RatingAfter > option.RatingBefore:
					facts.Add(new RoomOptionFact(null, localization.Get("room.rating", option.RatingBefore, option.RatingAfter), false));

					break;
				case RoomOptionKind.Software when option.UnlockCount > 0:
					facts.Add(new RoomOptionFact("work", localization.Get("room.unlocks", option.UnlockCount), false));

					break;
				case RoomOptionKind.Housing when option.MonthlyMinor != 0:
				case RoomOptionKind.Transport when option.MonthlyMinor != 0:
					facts.Add(new RoomOptionFact(null, localization.Get("room.per_month", GetSigned(option.MonthlyMinor, culture)), false));

					break;
				case RoomOptionKind.Business when option.Level > 0:
				case RoomOptionKind.BusinessUpgrade when option.Level > 0:
					facts.Add(new RoomOptionFact(null, localization.Get("finance.business.level", option.Level, option.MaxLevel), false));

					break;
				case RoomOptionKind.Tournament when option.Xp > 0:
					facts.Add(new RoomOptionFact(null, localization.Get("room.xp", option.Xp.ToString("N0", culture)), false));

					break;
			}

			if (option.DurationMinutes > 0)
			{
				facts.Add(new RoomOptionFact("clock", RoomText.FormatDuration(localization, option.DurationMinutes), false));
			}

			if (option.EnergyDelta < 0)
			{
				facts.Add(new RoomOptionFact("energy", "−" + (-option.EnergyDelta).ToString("N0", culture), false));
			}

			return facts.AsReadOnly();
		}

		public static IReadOnlyList<RoomOptionFact> GetWorkFacts(ILocalizationService localization, RoomOption option, CultureInfo culture)
		{
			List<RoomOptionFact> facts = new List<RoomOptionFact>();

			if (option.Kind == RoomOptionKind.Promotion)
			{
				return facts.AsReadOnly();
			}

			if (!option.IsAvailable && option.MoneyDeltaMinor != 0)
			{
				facts.Add(new RoomOptionFact(null, GetSigned(option.MoneyDeltaMinor, culture), false));
			}

			if (option.DurationMinutes > 0)
			{
				facts.Add(new RoomOptionFact("clock", RoomText.FormatDuration(localization, option.DurationMinutes), false));
			}

			if (option.EnergyDelta < 0)
			{
				facts.Add(new RoomOptionFact("energy", "−" + (-option.EnergyDelta).ToString("N0", culture), false));
			}

			if (option.IsAvailable && option.Xp > 0)
			{
				facts.Add(new RoomOptionFact(null, localization.Get("room.xp", option.Xp.ToString("N0", culture)), false));
			}

			return facts.AsReadOnly();
		}

		private static string GetSigned(long minorUnits, CultureInfo culture)
		{
			return (minorUnits < 0 ? "−" : "+") + RoomText.FormatMoney(Math.Abs(minorUnits), culture);
		}
	}
}
