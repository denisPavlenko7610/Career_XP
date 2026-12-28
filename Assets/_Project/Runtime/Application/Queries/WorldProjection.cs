using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class WorldProjection
	{
		internal WorldProjection(
			int year,
			IReadOnlyList<WorldNewsProjection> news,
			IReadOnlyList<WorldTrendProjection> trends,
			IReadOnlyList<string> vacancyNameKeys,
			int vacancyDaysLeft,
			WorldChoiceProjection choice)
		{
			Year = year;
			News = news ?? throw new ArgumentNullException(nameof(news));
			Trends = trends ?? throw new ArgumentNullException(nameof(trends));
			VacancyNameKeys = vacancyNameKeys ?? throw new ArgumentNullException(nameof(vacancyNameKeys));
			VacancyDaysLeft = vacancyDaysLeft;
			Choice = choice;
		}

		public int Year { get; }

		public IReadOnlyList<WorldNewsProjection> News { get; }

		public IReadOnlyList<WorldTrendProjection> Trends { get; }

		public IReadOnlyList<string> VacancyNameKeys { get; }

		public int VacancyDaysLeft { get; }

		public WorldChoiceProjection Choice { get; }
	}

	public sealed class WorldNewsProjection
	{
		internal WorldNewsProjection(WorldNews news, bool isActive)
		{
			Id = news.Definition.Id;
			Day = news.Day;
			Year = news.Year;
			Kind = news.Definition.Kind;
			Topic = news.Definition.Topic;
			DemandBps = news.Definition.DemandBps;
			TitleKey = news.Definition.TitleKey;
			BodyKey = news.Definition.BodyKey;
			IsActive = isActive;
		}

		public ContentId Id { get; }

		public int Day { get; }

		public int Year { get; }

		public WorldNewsKind Kind { get; }

		public WorldTopic Topic { get; }

		public int DemandBps { get; }

		public string TitleKey { get; }

		public string BodyKey { get; }

		public bool IsActive { get; }
	}

	public readonly struct WorldTrendProjection
	{
		internal WorldTrendProjection(WorldTopic topic, int demandBps)
		{
			Topic = topic;
			DemandBps = demandBps;
		}

		public WorldTopic Topic { get; }

		public int DemandBps { get; }
	}

	public sealed class WorldChoiceProjection
	{
		internal WorldChoiceProjection(
			WorldChoiceDefinition choice,
			IReadOnlyList<WorldChoiceOptionProjection> options,
			bool isResolved,
			int daysLeft)
		{
			Id = choice.Id;
			TitleKey = choice.TitleKey;
			BodyKey = choice.BodyKey;
			Options = options;
			IsResolved = isResolved;
			DaysLeft = daysLeft;
		}

		public ContentId Id { get; }

		public string TitleKey { get; }

		public string BodyKey { get; }

		public IReadOnlyList<WorldChoiceOptionProjection> Options { get; }

		public bool IsResolved { get; }

		public int DaysLeft { get; }
	}

	public sealed class WorldChoiceOptionProjection
	{
		internal WorldChoiceOptionProjection(string textKey, WorldChoiceOutcome outcome, RequirementFailure failure)
		{
			TextKey = textKey;
			Outcome = outcome;
			Failure = failure;
		}

		public string TextKey { get; }

		public WorldChoiceOutcome Outcome { get; }

		public RequirementFailure Failure { get; }

		public bool IsAvailable
		{
			get { return Failure == RequirementFailure.None; }
		}
	}
}
