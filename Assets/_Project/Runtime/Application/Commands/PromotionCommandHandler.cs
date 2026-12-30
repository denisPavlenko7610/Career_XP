using System;

namespace CareerXP
{
	public sealed class PromotionCommandHandler : ISessionCommandHandler<PromoteCareerCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly OperationLedger _ledger;

		public PromotionCommandHandler(GameState state, ContentCatalog<CareerRankDefinition> ranks, OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PromoteCareerCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PromoteCareerCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.TargetRankId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, RequirementFailure.None, command.TargetRankId);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			IsBusy = true;

			try
			{
				CommandResult result = Process(command);
				_ledger.Record(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(PromoteCareerCommand command)
		{
			if (!_ranks.TryGet(_state.Career.CurrentRankId, out CareerRankDefinition currentRank))
			{
				return Refuse(CommandStatus.UnknownRank, RequirementFailure.None, _state.Career.CurrentRankId);
			}

			if (!_ranks.TryGet(command.TargetRankId, out CareerRankDefinition targetRank))
			{
				return Refuse(CommandStatus.UnknownRank, RequirementFailure.None, command.TargetRankId);
			}

			if ((long)targetRank.Rank != (long)currentRank.Rank + 1)
			{
				return Refuse(CommandStatus.RequirementNotMet, RequirementFailure.RankTooLow, targetRank.Id);
			}

			RequirementContext context = new RequirementContext(
				_state.Character,
				_ranks,
				currentRank.Id,
				_state.Career.CompletedCourseIds,
				_state.Software != null ? _state.Software.OwnedSoftwareIds : new ContentId[0],
				_state.PcRating,
				_state.Career.TournamentWins);
			RequirementResult requirement = RequirementEvaluator.Evaluate(RequirementEvaluator.ForPromotion(targetRank), context);

			if (!requirement.IsMet)
			{
				return Refuse(CommandStatus.RequirementNotMet, requirement.Reason, targetRank.Id);
			}

			if (!_state.Career.TryPromote(currentRank, targetRank))
			{
				return Refuse(CommandStatus.RequirementNotMet, RequirementFailure.RankTooLow, targetRank.Id);
			}

			_state.Log.Record(_state.Clock.TotalMinutes, targetRank.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes);
		}

		private CommandResult Refuse(CommandStatus status, RequirementFailure failure, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "promotion", CommandOutcome.Refused, failure == RequirementFailure.None ? status.ToString() : failure.ToString());

			return CommandResult.Refused(status, failure, reference, minute);
		}
	}
}