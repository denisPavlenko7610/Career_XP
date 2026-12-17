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