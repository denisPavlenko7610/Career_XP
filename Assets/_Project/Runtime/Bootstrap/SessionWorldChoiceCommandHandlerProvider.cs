using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionWorldChoiceCommandHandlerProvider : IGameSessionCommandHandlerProvider<WorldChoiceCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;
		private readonly SessionWorldMarketProvider _marketProvider;

		public SessionWorldChoiceCommandHandlerProvider(
			GameSession session,
			ClassicCatalogProvider catalogProvider,
			SessionWorldMarketProvider marketProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
			_marketProvider = marketProvider;
		}

		public bool TryGetHandler(out WorldChoiceCommandHandler handler)
		{
			WorldMarket market = _marketProvider.GetMarket();

			if (market == null || !_catalogProvider.IsLoaded)
			{
				handler = null;

				return false;
			}

			handler = new WorldChoiceCommandHandler(_session.State, _catalogProvider.Catalog.Ranks, market);

			return true;
		}
	}
}
