using System;

namespace CareerXP
{
	public sealed class TransportTradeCommandHandler : ISessionCommandHandler<TransportTradeCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<TransportDefinition> _transports;
		private readonly OperationLedger _ledger;

		public TransportTradeCommandHandler(GameState state, ContentCatalog<TransportDefinition> transports, OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_transports = transports ?? throw new ArgumentNullException(nameof(transports));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<TransportTradeCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(TransportTradeCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy, command.TransportId);
			}

			if (command.OperationId == Guid.Empty || !Enum.IsDefined(typeof(TransportTradeAction), command.Action))
			{
				return Refuse(CommandStatus.InvalidOperation, command.TransportId);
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

				if (result.Status != CommandStatus.TransportPurchaseCancelled
					&& result.Status != CommandStatus.TransportSaleCancelled)
				{
					_ledger.Record(command.OperationId, result);
				}

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process(TransportTradeCommand command)
		{
			if (!_transports.TryGet(command.TransportId, out TransportDefinition transport))
			{
				return Refuse(CommandStatus.UnknownTransport, command.TransportId);
			}

			if (command.Action == TransportTradeAction.Purchase)
			{
				return Purchase(command, transport);
			}

			return Sell(command, transport);
		}

		private CommandResult Purchase(TransportTradeCommand command, TransportDefinition transport)
		{
			if (_state.Transport.ActiveTransportId.HasValue)
			{
				return Refuse(CommandStatus.TransportAlreadyOwned, transport.Id);
			}

			if (!command.IsConfirmed)
			{
				return CommandResult.Refused(
					CommandStatus.TransportPurchaseCancelled,
					RequirementFailure.None,
					transport.Id,
					_state.Clock.TotalMinutes);
			}

			Money price = Money.FromCents(transport.PriceMinor);

			if (!_state.Character.Wallet.TrySpend(price))
			{
				return Refuse(CommandStatus.InsufficientFunds, transport.Id);
			}

			if (!_state.Transport.SetActiveTransport(transport.Id, _transports))
			{
				_state.Character.Wallet.TryDeposit(price);

				return Refuse(CommandStatus.UnknownTransport, transport.Id);
			}

			RecordTransaction(command, FinancialTransactionType.Expense, -transport.PriceMinor, "finance.journal.source.transport_purchase");
			_state.Log.Record(_state.Clock.TotalMinutes, "transport.purchase." + transport.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, -transport.PriceMinor);
		}

		private CommandResult Sell(TransportTradeCommand command, TransportDefinition transport)
		{
			if (!_state.Transport.ActiveTransportId.HasValue || _state.Transport.ActiveTransportId.Value != transport.Id)
			{
				return Refuse(CommandStatus.TransportNotOwned, transport.Id);
			}

			if (!command.IsConfirmed)
			{
				return CommandResult.Refused(
					CommandStatus.TransportSaleCancelled,
					RequirementFailure.None,
					transport.Id,
					_state.Clock.TotalMinutes);
			}

			Money saleValue = Money.FromCents(transport.GetResaleValueMinor());

			if (!_state.Character.Wallet.Balance.TryAdd(saleValue, out Money balanceAfterSale))
			{
				return Refuse(CommandStatus.WalletLimitExceeded, transport.Id);
			}

			if (!_state.Transport.Sell(transport.Id))
			{
				return Refuse(CommandStatus.TransportNotOwned, transport.Id);
			}

			_state.Character.Wallet.Restore(balanceAfterSale);
			RecordTransaction(command, FinancialTransactionType.Income, saleValue.Cents, "finance.journal.source.transport_sale");
			_state.Log.Record(_state.Clock.TotalMinutes, "transport.sale." + transport.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, saleValue.Cents);
		}

		private void RecordTransaction(
			TransportTradeCommand command,
			FinancialTransactionType type,
			long walletDeltaMinor,
			string sourceKey)
		{
			long amountMinor = Math.Abs(walletDeltaMinor);

			if (amountMinor == 0)
			{
				return;
			}

			_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
				command.OperationId.ToString("N"),
				type,
				sourceKey,
				_state.Clock.TotalMinutes,
				amountMinor,
				walletDeltaMinor,
				0));
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "transport", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}
	}
}