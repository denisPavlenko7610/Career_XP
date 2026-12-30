using System;

namespace CareerXP.Presentation
{
	public sealed class BusinessIncomeTicker
	{
		public const int StepMilliseconds = 1000;
		public const int SaveMilliseconds = 60000;
		private const double MaximumTickSeconds = 1d;

		private readonly GameSession _session;
		private readonly IGameSessionCommandHandlerProvider<BusinessIncomeCommandHandler> _handlerProvider;
		private readonly AutoSaveCommandService _autoSave;
		private Guid _sessionId;
		private double _pendingMilliseconds;
		private int _unsavedMilliseconds;

		public BusinessIncomeTicker(
			GameSession session,
			IGameSessionCommandHandlerProvider<BusinessIncomeCommandHandler> handlerProvider,
			AutoSaveCommandService autoSave)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_handlerProvider = handlerProvider ?? throw new ArgumentNullException(nameof(handlerProvider));
			_autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
		}

		public bool Tick(double elapsedSeconds)
		{
			if (elapsedSeconds < 0d || double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds))
			{
				throw new ArgumentOutOfRangeException(nameof(elapsedSeconds), elapsedSeconds, "elapsedSeconds must be finite and not negative");
			}

			if (_sessionId != _session.SessionId)
			{
				_sessionId = _session.SessionId;
				_pendingMilliseconds = 0d;
				_unsavedMilliseconds = 0;
			}

			if (!_session.HasState || _session.State.Businesses.OwnedBusinesses.Count == 0)
			{
				_pendingMilliseconds = 0d;

				return false;
			}

			_pendingMilliseconds += Math.Min(elapsedSeconds, MaximumTickSeconds) * 1000d;

			if (_pendingMilliseconds < StepMilliseconds || !_handlerProvider.TryGetHandler(out BusinessIncomeCommandHandler handler))
			{
				return false;
			}

			int milliseconds = (int)_pendingMilliseconds;
			_pendingMilliseconds -= milliseconds;
			long walletDeltaMinor = handler.Advance(milliseconds);
			_unsavedMilliseconds += milliseconds;

			if (_unsavedMilliseconds >= SaveMilliseconds)
			{
				Save();
			}

			return walletDeltaMinor != 0;
		}

		public void Save()
		{
			if (_unsavedMilliseconds == 0 || !_session.HasState || _sessionId != _session.SessionId)
			{
				return;
			}

			_unsavedMilliseconds = 0;
			_ = _autoSave.SaveChangeAsync(_session);
		}
	}
}