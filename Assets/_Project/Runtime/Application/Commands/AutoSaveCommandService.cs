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

		public AutoSaveCommandTicket Begin<TCommand>(
			GameSession session,
			ISessionCommandHandler<TCommand> handler,
			TCommand command,
			CancellationToken cancellationToken = default
		)
		{
			ValidateHandler(session, handler, handler?.State, cancellationToken);
			CommandResult result = handler.Handle(command);

			return new AutoSaveCommandTicket(result, SaveCommandResult(session, result, cancellationToken));
		}

		public async Task<AutoSaveCommandResult> HandleAsync<TCommand>(
			GameSession session,
			ISessionCommandHandler<TCommand> handler,
			TCommand command,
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
			ValidateHandler(session, handler, handler?.State, cancellationToken);
			TournamentPlayResult result = handler.Handle(command);

			return new AutoSaveTournamentCommandTicket(result, SaveCommandResult(session, result.CommandResult, cancellationToken));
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

		private static void ValidateHandler(
			GameSession session,
			object handler,
			GameState state,
			CancellationToken cancellationToken)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			if (!session.HasState || !ReferenceEquals(session.State, state))
			{
				throw new InvalidOperationException("The command handler must use the active session state");
			}

			cancellationToken.ThrowIfCancellationRequested();
		}

		private Task<SaveStatus?> SaveCommandResult(GameSession session, CommandResult result, CancellationToken cancellationToken)
		{
			if (!result.Succeeded)
			{
				return Task.FromResult<SaveStatus?>(null);
			}

			if (!result.IsReplay)
			{
				session.NotifyStateChanged();
			}

			return QueueSaveAsync(session.CaptureSaveData(), cancellationToken);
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