using System;

namespace CareerXP
{
	public sealed class GoodsPurchaseCommandHandler : ISessionCommandHandler<GoodsPurchaseCommand>
	{
		private readonly GameState _state;
		private readonly ContentCatalog<GoodsDefinition> _goods;
		private readonly WorldMarket _market;
		private readonly OperationLedger _ledger;

		public GoodsPurchaseCommandHandler(
			GameState state,
			ContentCatalog<GoodsDefinition> goods,
			WorldMarket market = null,
			OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_goods = goods ?? throw new ArgumentNullException(nameof(goods));
			_market = market;
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<GoodsPurchaseCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(GoodsPurchaseCommand command)
		{
			if (IsBusy)
			{
				return CommandResult.Refused(CommandStatus.Busy, RequirementFailure.None, command.GoodsId, _state.Clock.TotalMinutes);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation, command.GoodsId);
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

		private CommandResult Process(GoodsPurchaseCommand command)
		{
			if (!_goods.TryGet(command.GoodsId, out GoodsDefinition goods))
			{
				return Refuse(CommandStatus.UnknownGoods, command.GoodsId);
			}

			if (_market != null && _market.Timeline.GetYear(_state.Clock.TotalMinutes) < goods.FromYear)
			{
				return Refuse(CommandStatus.GoodsNotReleased, goods.Id);
			}

			GoodsPurchaseResult purchaseResult = _state.Goods.Purchase(goods, _state.Character.Wallet, out long moneyDeltaMinor);

			if (purchaseResult != GoodsPurchaseResult.Purchased)
			{
				return Refuse(ToCommandStatus(purchaseResult), goods.Id);
			}

			if (moneyDeltaMinor != 0)
			{
				_state.FinancialJournal.Record(new FinancialTransactionSnapshot(
					command.OperationId.ToString("N"),
					FinancialTransactionType.Expense,
					goods.NameKey,
					_state.Clock.TotalMinutes,
					-moneyDeltaMinor,
					moneyDeltaMinor,
					0));
			}

			_state.Log.Record(_state.Clock.TotalMinutes, "goods.purchase." + goods.Id.Value, CommandOutcome.Success);

			return CommandResult.Success(_state.Clock.TotalMinutes, moneyDeltaMinor);
		}

		private CommandResult Refuse(CommandStatus status, ContentId reference)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, reference.IsValid ? reference.Value : "goods", CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, reference, minute);
		}

		private static CommandStatus ToCommandStatus(GoodsPurchaseResult result)
		{
			switch (result)
			{
				case GoodsPurchaseResult.AlreadyOwned:
					return CommandStatus.GoodsAlreadyOwned;
				case GoodsPurchaseResult.InsufficientFunds:
					return CommandStatus.InsufficientFunds;
				default:
					throw new ArgumentOutOfRangeException(nameof(result), result, "Unsupported goods purchase result");
			}
		}
	}
}
