using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class WorldMarket
	{
		private const int StartingXpPerHour = 10;
		private const int XpPerHourPerRank = 5;

		private readonly WorldTimeline _timeline;
		private readonly Dictionary<ContentId, List<WorldGigEraDefinition>> _gigEras =
			new Dictionary<ContentId, List<WorldGigEraDefinition>>();

		public WorldMarket(WorldTimeline timeline)
		{
			_timeline = timeline ?? throw new ArgumentNullException(nameof(timeline));

			foreach (WorldGigEraDefinition era in timeline.Catalog.GigEras.All)
			{
				if (!_gigEras.TryGetValue(era.GigId, out List<WorldGigEraDefinition> eras))
				{
					eras = new List<WorldGigEraDefinition>();
					_gigEras.Add(era.GigId, eras);
				}

				eras.Add(era);
			}
		}

		public WorldTimeline Timeline
		{
			get { return _timeline; }
		}

		public static int GetXpPerHour(CareerRankDefinition rank)
		{
			if (rank == null)
			{
				throw new ArgumentNullException(nameof(rank));
			}

			return StartingXpPerHour + XpPerHourPerRank * (rank.Rank - 1);
		}

		public WorldGigOffer GetOffer(GigDefinition gig, long minute)
		{
			if (gig == null)
			{
				throw new ArgumentNullException(nameof(gig));
			}

			WorldGigEraDefinition era = FindEra(gig.Id, _timeline.GetYear(minute));

			if (era == null)
			{
				return new WorldGigOffer(gig, null, RewardCalculator.NeutralMultiplierBps, false);
			}

			int demandBps = _timeline.GetDemandBps(era.Topic, minute);
			GigDefinition offer = new GigDefinition(
				gig.Id,
				era.NameKey,
				gig.DurationMinutes,
				ApplyBps(gig.RewardMinor, demandBps),
				gig.RewardXp,
				gig.EnergyCost,
				gig.RequiredRankId,
				gig.MinPcRating,
				gig.RequiredSoftwareId,
				gig.RequiresTravel);

			return new WorldGigOffer(offer, era.Topic, demandBps, false);
		}

		public IReadOnlyList<WorldGigOffer> GetVacancies(CareerRankDefinition rank, long minute)
		{
			if (rank == null)
			{
				throw new ArgumentNullException(nameof(rank));
			}

			List<WorldGigOffer> offers = new List<WorldGigOffer>();

			foreach (WorldVacancyDefinition vacancy in _timeline.GetVacancies(minute))
			{
				int demandBps = _timeline.GetDemandBps(vacancy.Topic, minute);
				int hours = vacancy.DurationMinutes / GameCalendar.MinutesPerHour;
				long rewardMinor = RewardCalculator.Income(
					Money.FromCents(checked(rank.PayMinorPerHour * hours)),
					vacancy.PayBps,
					demandBps).Cents;
				GigDefinition gig = new GigDefinition(
					vacancy.Id,
					vacancy.NameKey,
					vacancy.DurationMinutes,
					rewardMinor,
					GetXpPerHour(rank) * hours,
					vacancy.EnergyCost,
					rank.Id,
					0,
					null);
				offers.Add(new WorldGigOffer(gig, vacancy.Topic, demandBps, true));
			}

			return offers.AsReadOnly();
		}

		public bool TryGetVacancy(ContentId id, CareerRankDefinition rank, long minute, out WorldGigOffer vacancy)
		{
			foreach (WorldGigOffer offer in GetVacancies(rank, minute))
			{
				if (offer.Gig.Id == id)
				{
					vacancy = offer;

					return true;
				}
			}

			vacancy = null;

			return false;
		}

		private WorldGigEraDefinition FindEra(ContentId gigId, int year)
		{
			if (!_gigEras.TryGetValue(gigId, out List<WorldGigEraDefinition> eras))
			{
				return null;
			}

			WorldGigEraDefinition current = null;

			foreach (WorldGigEraDefinition era in eras)
			{
				if (era.FromYear <= year && (current == null || era.FromYear > current.FromYear))
				{
					current = era;
				}
			}

			return current;
		}

		private static long ApplyBps(long amountMinor, int bps)
		{
			return RewardCalculator.Income(Money.FromCents(amountMinor), bps, RewardCalculator.NeutralMultiplierBps).Cents;
		}
	}
}
