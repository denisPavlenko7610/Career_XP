namespace CareerXP.Bootstrap
{
	public sealed class SessionBankTransferCommandHandlerProvider : IGameSessionCommandHandlerProvider<BankTransferCommandHandler>
	{
		private readonly GameSession _session;
		private GameState _state;
		private BankTransferCommandHandler _handler;

		public SessionBankTransferCommandHandlerProvider(GameSession session)
		{
			_session = session;
		}

		public bool TryGetHandler(out BankTransferCommandHandler handler)
		{
			if (!_session.HasState)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;

			if (!ReferenceEquals(_state, state))
			{
				_state = state;
				_handler = new BankTransferCommandHandler(state);
			}

			handler = _handler;

			return true;
		}
	}
}