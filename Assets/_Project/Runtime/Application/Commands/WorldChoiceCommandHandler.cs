using System;

namespace CareerXP
{
	public sealed class WorldChoiceCommandHandler : ISessionCommandHandler<WorldChoiceCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly WorldMarket _market;

		public WorldChoiceCommandHandler(GameState state, ContentCatalog<CareerRankDefinition> ranks, WorldMarket market)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_market = market ?? throw new ArgumentNullException(nameof(market));
		}

		public GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(WorldChoiceCommand command)
		{
			long minute = _state.Clock.TotalMinutes;

			if (!_market.Timeline.TryGetChoice(minute, out WorldChoiceDefinition choice, out Guid operationId)
				|| choice.Id != command.ChoiceId)
			{
				return CommandResult.Refused(CommandStatus.UnknownWorldChoice, RequirementFailure.None, command.ChoiceId, minute);
			}

			if (command.OptionIndex < 0 || command.OptionIndex >= WorldChoiceDefinition.OptionCount)
			{
				return CommandResult.Refused(CommandStatus.InvalidOperation, RequirementFailure.None, command.ChoiceId, minute);
			}

			if (_state.HasProcessedOperation(operationId))
			{
				return CommandResult.Success(minute).AsReplay();
			}

			CareerRankDefinition rank = _ranks.Get(_state.Career.CurrentRankId);
			WorldChoiceOutcome outcome = WorldChoiceOutcome.Create(choice.GetOption(command.OptionIndex), rank);
			RequirementFailure failure = outcome.Check(_state.Character);

			if (failure != RequirementFailure.None)
			{
				return CommandResult.Refused(CommandStatus.RequirementNotMet, failure, choice.Id, minute);
			}

			GameStateSnapshot before = _state.Capture();

			try
			{
				Apply(outcome);
				RecordTransaction(choice, operationId, outcome.MoneyMinor, minute);
				_state.RecordWorldChoiceOperation(operationId);
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(minute, choice.Id.Value, CommandOutcome.Failed);

				throw;
			}

			_state.Log.Record(minute, choice.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(minute, outcome.MoneyMinor, _state.Character.Xp - before.Character.Xp);
		}

		private void Apply(WorldChoiceOutcome outcome)
		{
			CharacterState character = _state.Character;
			Money amount = Money.FromCents(Math.Abs(outcome.MoneyMinor));
			bool isPaid = outcome.MoneyMinor < 0 ? character.Wallet.TrySpend(amount) : character.Wallet.TryDeposit(amount);

			if (!isPaid)
			{
				throw new OverflowException("world choice money could not be applied");
			}

			if (!character.TryApplyEnergy(outcome.Energy))
			{
				throw new InvalidOperationException("world choice energy requirement was not met");
			}

			character.AddXp(outcome.Xp);
			character.AddKarma(outcome.Karma);
		}

		private void RecordTransaction(WorldChoiceDefinition choice, Guid operationId, long moneyMinor, long minute)
		{
			if (moneyMinor == 0)
			{
				return;
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				operationId.ToString("N"),
				moneyMinor > 0 ? FinancialTransactionType.Income : FinancialTransactionType.Expense,
				choice.TitleKey,
				minute,
				Math.Abs(moneyMinor),
				moneyMinor,
				0));
		}
	}
}
