using System;

namespace CareerXP
{
	public sealed class OpenCorporationCommandHandler : ISessionCommandHandler<OpenCorporationCommand>
	{
		private static readonly ContentId CorporationId = ContentId.Create("classic.corporation");
		private readonly GameState _state;
		private readonly CorporationRequirements _requirements;
		private readonly OperationLedger _ledger;

		public OpenCorporationCommandHandler(GameState state, CorporationRequirements requirements, OperationLedger ledger = null)
		{
			_state = state ?? throw new ArgumentNullException(nameof(state));
			_requirements = requirements ?? throw new ArgumentNullException(nameof(requirements));
			_ledger = ledger ?? new OperationLedger(_state);
		}

		public bool IsBusy { get; private set; }

		GameState ISessionCommandHandler<OpenCorporationCommand>.State => State;

		internal GameState State
		{
			get { return _state; }
		}

		public CommandResult Handle(OpenCorporationCommand command)
		{
			if (IsBusy)
			{
				return Refuse(CommandStatus.Busy);
			}

			if (command.OperationId == Guid.Empty)
			{
				return Refuse(CommandStatus.InvalidOperation);
			}

			if (_ledger.TryGet(command.OperationId, out CommandResult previous))
			{
				return previous.AsReplay();
			}

			IsBusy = true;

			try
			{
				CommandResult result = Process();
				_ledger.Record(command.OperationId, result);

				return result;
			}
			finally
			{
				IsBusy = false;
			}
		}

		private CommandResult Process()
		{
			if (_state.Corporation.IsCreated)
			{
				return Refuse(CommandStatus.CorporationAlreadyCreated);
			}

			int playerBusinessCount = 0;

			for (int index = 0; index < _state.Businesses.OwnedBusinesses.Count; index++)
			{
				if (_state.Businesses.OwnedBusinesses[index].OwnerId == BusinessSnapshot.PlayerOwnerId)
				{
					playerBusinessCount++;
				}
			}

			if (playerBusinessCount < _requirements.MinimumBusinessCount)
			{
				return Refuse(CommandStatus.CorporationBusinessRequirementNotMet);
			}

			long walletBalanceMinor = _state.Character.Wallet.Balance.Cents;
			long bankBalanceMinor = _state.Bank.DepositBalance.Cents;

			if (walletBalanceMinor < _requirements.MinimumCapitalMinor
				&& bankBalanceMinor < _requirements.MinimumCapitalMinor - walletBalanceMinor)
			{
				return Refuse(CommandStatus.CorporationCapitalRequirementNotMet);
			}

			long minute = _state.Clock.TotalMinutes;

			if (!_state.Corporation.TryCreate(minute))
			{
				return Refuse(CommandStatus.CorporationAlreadyCreated);
			}

			_state.Log.Record(minute, "corporation.created", CommandOutcome.Success);

			return CommandResult.Success(minute);
		}

		private CommandResult Refuse(CommandStatus status)
		{
			long minute = _state.Clock.TotalMinutes;
			_state.Log.Record(minute, CorporationId.Value, CommandOutcome.Refused, status.ToString());

			return CommandResult.Refused(status, RequirementFailure.None, CorporationId, minute);
		}
	}
}