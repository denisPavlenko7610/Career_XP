using System;
using System.Threading;
using System.Threading.Tasks;

namespace CareerXP
{
	public sealed class AutoSaveCommandService
	{
		private readonly IGameSessionSavePort _savePort;
		private Task<SaveStatus?> _saveTail = Task.FromResult<SaveStatus?>(null);
		private int _pendingSaves;

		public AutoSaveCommandService(IGameSessionSavePort savePort)
		{
			_savePort = savePort ?? throw new ArgumentNullException(nameof(savePort));
		}

		public event Action<SaveStatus?> SaveStatusChanged;

		public bool IsBusy
		{
			get { return _pendingSaves > 0; }
		}

		public async Task WaitForPendingSavesAsync(CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();

			while (_pendingSaves > 0)
			{
				Task<SaveStatus?> saveTail = _saveTail;
				await saveTail;
				cancellationToken.ThrowIfCancellationRequested();
			}
		}

		public Task<SaveStatus?> SaveChangeAsync(GameSession session, CancellationToken cancellationToken = default)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			session.NotifyStateChanged();

			return QueueSaveAsync(session.CaptureSaveData(), cancellationToken);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			ActionCommandHandler handler,
			PerformActionCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			PromotionCommandHandler handler,
			PromoteCareerCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			GigWorkCommandHandler handler,
			PerformGigCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			PcEquipmentTradeCommandHandler handler,
			PcEquipmentTradeCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			SoftwarePurchaseCommandHandler handler,
			SoftwarePurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			GoodsPurchaseCommandHandler handler,
			GoodsPurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			CoursePurchaseCommandHandler handler,
			CoursePurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			HousingChangeCommandHandler handler,
			ChangeHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			HousingPurchaseCommandHandler handler,
			PurchaseHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			BusinessPurchaseCommandHandler handler,
			PurchaseBusinessCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			BusinessUpgradeCommandHandler handler,
			UpgradeBusinessCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			OpenCorporationCommandHandler handler,
			OpenCorporationCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			HousingSaleCommandHandler handler,
			SellHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			TransportTradeCommandHandler handler,
			TransportTradeCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			CourseStudyCommandHandler handler,
			CourseStudyCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			WorldChoiceCommandHandler handler,
			WorldChoiceCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			WorldChoiceCommandHandler handler,
			WorldChoiceCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			ActionCommandHandler handler,
			PerformActionCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			GigWorkCommandHandler handler,
			PerformGigCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			PromotionCommandHandler handler,
			PromoteCareerCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			PcEquipmentTradeCommandHandler handler,
			PcEquipmentTradeCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			SoftwarePurchaseCommandHandler handler,
			SoftwarePurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			GoodsPurchaseCommandHandler handler,
			GoodsPurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			CoursePurchaseCommandHandler handler,
			CoursePurchaseCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			HousingChangeCommandHandler handler,
			ChangeHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			HousingPurchaseCommandHandler handler,
			PurchaseHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			BusinessPurchaseCommandHandler handler,
			PurchaseBusinessCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			BusinessUpgradeCommandHandler handler,
			UpgradeBusinessCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			OpenCorporationCommandHandler handler,
			OpenCorporationCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			HousingSaleCommandHandler handler,
			SellHousingCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			TransportTradeCommandHandler handler,
			TransportTradeCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			CourseStudyCommandHandler handler,
			CourseStudyCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public AutoSaveCommandTicket Begin(
			GameSession session,
			BankTransferCommandHandler handler,
			BankTransferCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			CommandResult commandResult = handler.Handle(command);

			if (!commandResult.Succeeded)
			{
				return new AutoSaveCommandTicket(commandResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!commandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveCommandTicket(commandResult, saveTask);
		}

		public async Task<AutoSaveCommandResult> HandleAsync(
			GameSession session,
			BankTransferCommandHandler handler,
			BankTransferCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveCommandResult(ticket.CommandResult, saveStatus);
		}

		public AutoSaveTournamentCommandTicket Begin(
			GameSession session,
			TournamentPlayCommandHandler handler,
			TournamentPlayCommand command,
			CancellationToken cancellationToken = default
		)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, handler.State))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
			TournamentPlayResult playResult = handler.Handle(command);

			if (!playResult.CommandResult.Succeeded)
			{
				return new AutoSaveTournamentCommandTicket(playResult, Task.FromResult<SaveStatus?>(null));
			}

			if (!playResult.CommandResult.IsReplay)
			{
				session.NotifyStateChanged();
			}

			GameSessionSaveData data = session.CaptureSaveData();
			Task<SaveStatus?> saveTask = QueueSaveAsync(data, cancellationToken);

			return new AutoSaveTournamentCommandTicket(playResult, saveTask);
		}

		public async Task<AutoSaveTournamentCommandResult> HandleAsync(
			GameSession session,
			TournamentPlayCommandHandler handler,
			TournamentPlayCommand command,
			CancellationToken cancellationToken = default
		)
		{
			AutoSaveTournamentCommandTicket ticket = Begin(session, handler, command, cancellationToken);
			SaveStatus? saveStatus = await ticket.SaveTask;

			return new AutoSaveTournamentCommandResult(ticket.PlayResult, saveStatus);
		}

		private Task<SaveStatus?> QueueSaveAsync(GameSessionSaveData data, CancellationToken cancellationToken)
		{
			_pendingSaves++;
			Task<SaveStatus?> previous = _saveTail;
			TaskCompletionSource<SaveStatus?> completion = new TaskCompletionSource<SaveStatus?>();
			_saveTail = completion.Task;
			_ = ProcessSaveAsync(previous, completion, data, cancellationToken);

			return completion.Task;
		}

		private async Task ProcessSaveAsync(
			Task<SaveStatus?> previous,
			TaskCompletionSource<SaveStatus?> completion,
			GameSessionSaveData data,
			CancellationToken cancellationToken
		)
		{
			SaveStatus saveStatus = CareerXP.SaveStatus.Failed;

			try
			{
				try
				{
					await previous;
				}
				catch (Exception)
				{
				}

				cancellationToken.ThrowIfCancellationRequested();
				SaveResult<GameSessionSaveData> saved = await _savePort.SaveAsync(data, cancellationToken);
				saveStatus = saved.Status;
			}
			catch (OperationCanceledException)
			{
				saveStatus = CareerXP.SaveStatus.Failed;
			}
			catch (Exception)
			{
				saveStatus = CareerXP.SaveStatus.Failed;
			}
			finally
			{
				_pendingSaves--;
			}

			try
			{
				SaveStatusChanged?.Invoke(saveStatus);
			}
			catch (Exception exception)
			{
				completion.TrySetException(exception);

				return;
			}

			completion.TrySetResult(saveStatus);
		}
	}
}