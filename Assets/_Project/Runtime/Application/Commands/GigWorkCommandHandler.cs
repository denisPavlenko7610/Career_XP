using System;

namespace CareerXP
{
	public sealed class GigWorkCommandHandler : ISessionCommandHandler<PerformGigCommand>
	{
		private const int MinimumEnergy = 15;
		private const int MinimumSatiety = 20;

		private readonly GameState _state;
		private readonly ContentCatalog<GigDefinition> _gigs;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly ContentCatalog<TransportDefinition> _transports;
		private readonly ContentCatalog<HousingDefinition> _housing;
		private readonly OperationLedger _ledger;
		private readonly WorldMarket _market;

		public GigWorkCommandHandler(
			GameState state,
			ContentCatalog<GigDefinition> gigs,
			ContentCatalog<CareerRankDefinition> ranks,
			OperationLedger ledger = null,
			ContentCatalog<TransportDefinition> transports = null,
			ContentCatalog<HousingDefinition> housing = null,
			WorldMarket market = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_transports = transports;
			_housing = housing;
			_market = market;
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PerformGigCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PerformGigCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, RequirementFailure.None, command.GigId);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, RequirementFailure.None, command.GigId);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			if (_state.FinancialJournal.ContainsOperationId(command.OperationId))
			{
				return CommandResult.Success(_state.Clock.TotalMinutes).AsReplay();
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

		private CommandResult Process(PerformGigCommand command)
		{
			if (!TryGetGig(command.GigId, out GigDefinition gig))
			{
				return Refuse(CommandStatus.UnknownGig, RequirementFailure.None, command.GigId);
			}

			RequirementContext context = new RequirementContext(
				_state.Character,
				_ranks,
				_state.Career.CurrentRankId,
				_state.Career.CompletedCourseIds,
				_state.Software != null ? _state.Software.OwnedSoftwareIds : new ContentId[0],
				_state.PcRating,
				_state.Career.TournamentWins);
			RequirementResult gigRequirement = RequirementEvaluator.Evaluate(RequirementEvaluator.ForGig(gig), context);

			if (!gigRequirement.IsMet)
			{
				return Refuse(CommandStatus.RequirementNotMet, gigRequirement.Reason, gig.Id);
			}

			ActionDefinition action = new ActionDefinition(
				gig.Id,
				gig.NameKey,
				gig.DurationMinutes,
				0,
				new ActionRequirement(gig.Id, MinimumEnergy, MinimumSatiety, null),
				new ActionEffect(gig.Id, gig.RewardXp, -gig.EnergyCost, 0, gig.RewardMinor),
				0,
				"gig_work",
				gig.RequiresTravel);
			action = ActionTransportEffectResolver.Resolve(_state, action, _transports);
			RequirementResult actionRequirement = RequirementEvaluator.CheckAction(action, _state.Character, _state.PcRating);

			if (!actionRequirement.IsMet)
			{
				return Refuse(CommandStatus.RequirementNotMet, actionRequirement.Reason, gig.Id);
			}

			GameStateSnapshot before = _state.Capture();
			long scheduledWalletDeltaMinor;
			UnpaidRentEvent? unpaidRent = null;

			try
			{
				GameStateSnapshot outcome = ActionOutcomeCalculator.Calculate(
					before,
					action,
					_state.Needs,
					_state.Clock.Calendar,
					out scheduledWalletDeltaMinor,
					out unpaidRent,
					housingCatalog: _housing,
					transportCatalog: _transports);
				_state.Restore(outcome);
			}
			catch
			{
				_state.Restore(before);
				_state.Log.Record(before.Minute, gig.Id.Value, CommandOutcome.Failed);

				throw;
			}

			long moneyDeltaMinor = _state.Character.MoneyMinor - before.Character.Money.Cents;
			long gigMoneyDeltaMinor = moneyDeltaMinor - scheduledWalletDeltaMinor;

			if (gigMoneyDeltaMinor != 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					gigMoneyDeltaMinor > 0 ? FinancialTransactionType.Income : FinancialTransactionType.Expense,
					gig.NameKey,
					_state.Clock.TotalMinutes,
					Math.Abs(gigMoneyDeltaMinor),
					gigMoneyDeltaMinor,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, gig.Id.Value, CommandOutcome.Success);

			long xpDelta = _state.Character.Xp - before.Character.Xp;

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor, xpDelta, unpaidRent);
		}

		private bool TryGetGig(ContentId gigId, out GigDefinition gig)
		{
			if (_gigs.TryGet(gigId, out gig))
			{
				if (_market != null)
				{
					gig = _market.GetOffer(gig, _state.Clock.TotalMinutes).Gig;
				}

				return true;
			}

			if (_market == null
				|| !_ranks.TryGet(_state.Career.CurrentRankId, out CareerRankDefinition rank)
				|| !_market.TryGetVacancy(gigId, rank, _state.Clock.TotalMinutes, out WorldGigOffer vacancy))
			{
				return false;
			}

			gig = vacancy.Gig;

			return true;
		}

		private CommandResult Refuse(CommandStatus status, RequirementFailure failure, ContentId reference)
		{
			return CommandResult.Refused(status, failure, reference, _state.Clock.TotalMinutes);
		}
	}
}