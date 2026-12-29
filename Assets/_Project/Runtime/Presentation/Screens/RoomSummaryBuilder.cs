using System;
using System.Globalization;
using RD.Localization;

namespace CareerXP.Presentation
{
	public static class RoomSummaryBuilder
	{
		private const int FullNeed = 100;

		public static RoomSummary Get(
			ILocalizationService localization,
			GameSessionProjection projection,
			RoomOptionKind kind,
			CultureInfo culture)
		{
			if (localization == null)
			{
				throw new ArgumentNullException(nameof(localization));
			}

			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			switch (RoomSectionMap.GetListKind(kind))
			{
				case RoomOptionKind.Work when projection.CareerWork != null:
					return GetWork(localization, projection.CareerWork, culture);
				case RoomOptionKind.Food:
					return GetCount(localization, "room.sum.food", projection.Snapshot.Satiety, FullNeed);
				case RoomOptionKind.Rest:
					return GetCount(localization, "room.sum.rest", projection.Snapshot.Energy, FullNeed);
				case RoomOptionKind.Goods when projection.Goods != null:
					return GetCount(
						localization,
						localization.Get("room.sum.goods", RoomText.FormatPercent(projection.Goods.RestBonusBps, culture)),
						projection.Goods.OwnedCount,
						projection.Goods.TotalCount);
				case RoomOptionKind.Course when projection.Learning != null:
					return GetCourses(localization, projection.Learning);
				case RoomOptionKind.Tournament when projection.CareerWork?.NextRank != null:
					return GetTournaments(localization, projection.CareerWork.NextRank, culture);
				case RoomOptionKind.Part when projection.PcEquipment != null:
					return GetPc(localization, projection, culture);
				case RoomOptionKind.Software when projection.Software != null:
					return GetSoftware(localization, projection.Software);
				case RoomOptionKind.Deposit when projection.Bank != null:
					return new RoomSummary(
						localization.Get("room.sum.deposit", RoomText.FormatMoney(projection.Bank.DepositBalance.Cents, culture)),
						localization.Get("room.per_month", GetSigned(projection.Bank.ProjectedInterest.Cents, "+", culture)));
				case RoomOptionKind.Housing when projection.Property != null:
					return new RoomSummary(
						localization.Get("room.rest_bonus", FormatBonus(projection.Property.CurrentHousingEffectBps, culture)),
						GetExpenses(localization, projection.Property, culture));
				case RoomOptionKind.Transport when projection.Property != null:
					return new RoomSummary(
						projection.Property.CurrentTransportEffectBps == 0
							? localization.Get("room.transport")
							: localization.Get("room.travel_bonus", FormatBonus(projection.Property.CurrentTransportEffectBps, culture)),
						GetExpenses(localization, projection.Property, culture));
				case RoomOptionKind.Business when projection.Business != null:
					return new RoomSummary(
						localization.Get("room.sum.business", projection.Business.OwnedCount, projection.Business.Businesses.Count),
						localization.Get("room.per_minute", GetSigned(projection.Business.OwnedNetPerMinuteMinor, "+", culture)),
						GetProgress(projection.Business.OwnedCount, projection.Business.Businesses.Count));
				default:
					return null;
			}
		}

		private static RoomSummary GetWork(ILocalizationService localization, CareerWorkProjection career, CultureInfo culture)
		{
			string rank = localization.Get(career.CurrentRank.NameKey);
			string xp = career.CurrentXp.ToString("N0", culture);

			return career.NextRank == null
				? new RoomSummary(rank, localization.Get("room.sum.xp", xp))
				: new RoomSummary(
					rank,
					localization.Get("room.sum.xp", localization.Get("room.goal.value", xp, career.NextRank.XpRequired.ToString("N0", culture))),
					GetProgress(career.CurrentXp, career.NextRank.XpRequired));
		}

		private static RoomSummary GetPc(ILocalizationService localization, GameSessionProjection projection, CultureInfo culture)
		{
			string rating = projection.PcEquipment.CurrentRating.ToString("N0", culture);
			CareerRankProjection next = projection.CareerWork?.NextRank;

			return next == null || next.MinPcRating <= projection.PcEquipment.CurrentRating
				? new RoomSummary(localization.Get("room.goal.pc"), rating)
				: new RoomSummary(
					localization.Get("room.sum.pc", localization.Get(next.NameKey)),
					localization.Get("room.goal.value", rating, next.MinPcRating.ToString("N0", culture)),
					GetProgress(projection.PcEquipment.CurrentRating, next.MinPcRating));
		}

		private static RoomSummary GetTournaments(ILocalizationService localization, CareerRankProjection next, CultureInfo culture)
		{
			string wins = next.CurrentTournamentWins.ToString("N0", culture);

			return next.TournamentWinsRequired <= next.CurrentTournamentWins
				? new RoomSummary(localization.Get("room.sum.wins"), wins)
				: new RoomSummary(
					localization.Get("room.sum.wins"),
					localization.Get("room.goal.value", wins, next.TournamentWinsRequired.ToString("N0", culture)),
					GetProgress(next.CurrentTournamentWins, next.TournamentWinsRequired));
		}

		private static RoomSummary GetCourses(ILocalizationService localization, LearningProjection learning)
		{
			int completed = 0;

			foreach (LearningCourseProjection course in learning.Courses)
			{
				if (course.IsCompleted)
				{
					completed++;
				}
			}

			return GetCount(localization, "room.sum.courses", completed, learning.Courses.Count);
		}

		private static RoomSummary GetSoftware(ILocalizationService localization, SoftwareProjection software)
		{
			int owned = 0;

			foreach (SoftwareLicenseProjection license in software.Licenses)
			{
				if (license.IsOwned)
				{
					owned++;
				}
			}

			return GetCount(localization, "room.sum.software", owned, software.Licenses.Count);
		}

		private static RoomSummary GetCount(ILocalizationService localization, string textOrKey, int value, int total)
		{
			string text = textOrKey.StartsWith("room.sum.", StringComparison.Ordinal) ? localization.Get(textOrKey) : textOrKey;

			return new RoomSummary(text, localization.Get("room.goal.value", value, total), GetProgress(value, total));
		}

		private static string GetExpenses(ILocalizationService localization, PropertyProjection property, CultureInfo culture)
		{
			return localization.Get("room.per_month", GetSigned(property.CurrentMonthlyExpensesMinor, "−", culture));
		}

		private static string GetSigned(long minorUnits, string sign, CultureInfo culture)
		{
			return (minorUnits == 0 ? string.Empty : sign) + RoomText.FormatMoney(minorUnits, culture);
		}

		private static string FormatBonus(int basisPoints, CultureInfo culture)
		{
			return (basisPoints / 100m).ToString("0.##", culture);
		}

		private static float GetProgress(long value, long total)
		{
			return total <= 0 ? 1f : Math.Min(1f, Math.Max(0f, (float)value / total));
		}
	}
}
