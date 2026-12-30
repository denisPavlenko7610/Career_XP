using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionPcEquipmentTradeCommandHandlerProvider : IGameSessionCommandHandlerProvider<PcEquipmentTradeCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private GameState _state;
		private PcEquipmentTradeCommandHandler _handler;

		public SessionPcEquipmentTradeCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out PcEquipmentTradeCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded || _session.State.Equipment == null)
			{
				handler = null;

				return false;
			}

			GameState state = _session.State;

			if (!ReferenceEquals(_state, state))
			{
				_state = state;
				_handler = new PcEquipmentTradeCommandHandler(state, _catalogProvider.Catalog.Equipment);
			}

			handler = _handler;

			return true;
		}
	}
}