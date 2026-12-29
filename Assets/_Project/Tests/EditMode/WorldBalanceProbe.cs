using System;
using System.Threading.Tasks;
using CareerXP.Infrastructure.Content;
using NUnit.Framework;

namespace CareerXP.Tests
{
	internal sealed class WorldBalanceProbe
	{
		internal enum ChoiceGoal
		{
			Skip,
			Money,
			Experience
		}

		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly ChoiceGoal _goal;
		private readonly WorldChoiceCommandHandler _handler;

		private WorldBalanceProbe(
			GameState state,
			ContentCatalog<CareerRankDefinition> ranks,
			WorldMarket market,
			ChoiceGoal goal)
		{
			_state = state;
			_ranks = ranks;
			_goal = goal;
			Market = market;
			_handler = new WorldChoiceCommandHandler(state, ranks, market);
		}

		internal WorldMarket Market { get; }

		internal int ChoiceCount { get; private set; }

		internal static async Task<WorldBalanceProbe> CreateAsync(
			ICatalogTextSource source,
			GameState state,
			ContentCatalog<CareerRankDefinition> ranks,
			long seed,
			ChoiceGoal goal)
		{
			WorldCatalogProvider provider = new WorldCatalogProvider(source);
			await provider.LoadAsync();

			return new WorldBalanceProbe(state, ranks, new WorldMarket(new WorldTimeline(provider.Catalog, seed)), goal);
		}

		internal bool TryTakeChoice()
		{
			if (_goal == ChoiceGoal.Skip
				|| !Market.Timeline.TryGetChoice(_state.Clock.TotalMinutes, out WorldChoiceDefinition choice, out Guid operationId)
				|| _state.HasProcessedOperation(operationId))
			{
				return false;
			}

			CareerRankDefinition rank = _ranks.Get(_state.Career.CurrentRankId);
			int selected = -1;
			long bestValue = long.MinValue;

			for (int index = 0; index < WorldChoiceDefinition.OptionCount; index++)
			{
				WorldChoiceOutcome outcome = WorldChoiceOutcome.Create(choice.GetOption(index), rank);
				long value = _goal == ChoiceGoal.Money ? outcome.MoneyMinor : outcome.Xp;

				bool keepsKarma = _state.Character.Karma + outcome.Karma >= 0;

				if (keepsKarma && outcome.Check(_state.Character) == RequirementFailure.None && value > bestValue)
				{
					selected = index;
					bestValue = value;
				}
			}

			if (selected < 0)
			{
				return false;
			}

			CommandResult result = _handler.Handle(new WorldChoiceCommand(choice.Id, selected));
			Assert.IsTrue(result.Succeeded, result.ToString());
			ChoiceCount++;

			return true;
		}
	}
}
