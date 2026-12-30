using System;

namespace CareerXP
{
	public sealed class BusinessPurchaseCommandHandler : ISessionCommandHandler<PurchaseBusinessCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<BusinessDefinition> _businesses;
		private readonly ContentCatalog<CareerRankDefinition> _ranks;
		private readonly OperationLedger _ledger;

		public BusinessPurchaseCommandHandler(
			GameState state,
			ContentCatalog<BusinessDefinition> businesses,
			ContentCatalog<CareerRankDefinition> ranks,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_businesses = businesses ?? throw new ArgumentNullException(nameof(businesses));
			_ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<PurchaseBusinessCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(PurchaseBusinessCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, command.BusinessId);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.BusinessId);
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

		private CommandResult Process(PurchaseBusinessCommand command)
		{
			if (!_businesses.TryGet(command.BusinessId, out BusinessDefinition business))
			{
				return Refuse(CommandStatus.UnknownBusiness, command.BusinessId);
			}

			if (_state.Businesses.Owns(business.Id))
			{
				return Refuse(CommandStatus.BusinessAlreadyOwned, business.Id);
			}

			if (!_ranks.TryGet(_state.Career.CurrentRankId, out CareerRankDefinition currentRank)
				|| !_ranks.TryGet(business.RequiredRankId, out CareerRankDefinition requiredRank))
			{
				return Refuse(CommandStatus.UnknownRank, business.Id);
			}

			if (currentRank.Rank < requiredRank.Rank)
			{
				return Refuse(CommandStatus.BusinessRankNotMet, business.Id);
			}

			Money price = Money.FromCents(business.SetupCostMinor);

			if (!_state.Character.Wallet.TrySpend(price))
			{
				return Refuse(CommandStatus.InsufficientFunds, business.Id);
			}

			if (!_state.Businesses.TryPurchase(business.Id, BusinessSnapshot.PlayerOwnerId, _state.Clock.TotalMinutes))
			{
				_state.Character.Wallet.TryDeposit(price);

				return Refuse(CommandStatus.BusinessAlreadyOwned, business.Id);
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				command.OperationId.ToString("N"),
				FinancialTransactionType.Expense,
				"finance.journal.source.business_purchase",
				_state.Clock.TotalMinutes,
				business.SetupCostMinor,
				-business.SetupCostMinor,
				0));
			_state.Log.Record(_state.Clock.TotalMinutes, "business.purchase." + business.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, -business.SetupCostMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "business", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}