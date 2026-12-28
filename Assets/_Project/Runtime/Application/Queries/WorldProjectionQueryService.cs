using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class WorldProjectionQueryService
	{
		public const int MaximumNews = 30;

		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly WorldMarket _market;

		public WorldProjectionQueryService(GameState state, ContentCatalog<CareerRankDefinition> ranks, WorldMarket market)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_market = market ?? throw new ArgumentNullException(nameof(market));
		}

		public WorldProjection GetProjection()
		{
			long minute = _state.Clock.TotalMinutes;
			WorldTimeline timeline = _market.Timeline;

			List<string> vacancyNameKeys = new List<string>();

			foreach (WorldVacancyDefinition vacancy in timeline.GetVacancies(minute))
			{
				vacancyNameKeys.Add(vacancy.NameKey);
			}

			return new WorldProjection(
				timeline.GetYear(minute),
				GetNews(timeline, minute),
				GetTrends(timeline, minute),
				vacancyNameKeys.AsReadOnly(),
				timeline.GetVacancyDaysLeft(minute),
				GetChoice(timeline, minute));
		}

		private static IReadOnlyList<WorldNewsProjection> GetNews(WorldTimeline timeline, long minute)
		{
			IReadOnlyList<WorldNews> news = timeline.GetNews(minute);
			int day = WorldTimeline.GetDay(minute);
			List<WorldNewsProjection> latest = new List<WorldNewsProjection>();

			for (int index = news.Count - 1; index >= 0 && latest.Count < MaximumNews; index--)
			{
				latest.Add(new WorldNewsProjection(news[index], news[index].IsActive(day)));
			}

			return latest.AsReadOnly();
		}

		private static IReadOnlyList<WorldTrendProjection> GetTrends(WorldTimeline timeline, long minute)
		{
			List<WorldTrendProjection> trends = new List<WorldTrendProjection>();

			foreach (WorldTopic topic in Enum.GetValues(typeof(WorldTopic)))
			{
				trends.Add(new WorldTrendProjection(topic, timeline.GetDemandBps(topic, minute)));
			}

			trends.Sort((left, right) =>
			{
				int byDemand = right.DemandBps.CompareTo(left.DemandBps);

				return byDemand != 0 ? byDemand : left.Topic.CompareTo(right.Topic);
			});

			return trends.AsReadOnly();
		}

		private WorldChoiceProjection GetChoice(WorldTimeline timeline, long minute)
		{
			if (!timeline.TryGetChoice(minute, out WorldChoiceDefinition choice, out Guid operationId))
			{
				return null;
			}

			CareerRankDefinition rank = _ranks.Get(_state.Career.CurrentRankId);
			List<WorldChoiceOptionProjection> options = new List<WorldChoiceOptionProjection>();

			for (int index = 0; index < WorldChoiceDefinition.OptionCount; index++)
			{
				WorldChoiceOutcome outcome = WorldChoiceOutcome.Create(choice.GetOption(index), rank);
				options.Add(new WorldChoiceOptionProjection(choice.GetOptionKey(index), outcome, outcome.Check(_state.Character)));
			}

			return new WorldChoiceProjection(
				choice,
				options.AsReadOnly(),
				_state.HasProcessedOperation(operationId),
				timeline.GetChoiceDaysLeft(minute));
		}
	}
}
