using CareerXP.Infrastructure.Content;

namespace CareerXP.Bootstrap
{
	public sealed class SessionAdRewardCommandHandlerProvider : IGameSessionCommandHandlerProvider<AdRewardCommandHandler>
	{
		private readonly GameSession _session;
		private readonly ClassicCatalogProvider _catalogProvider;

		public SessionAdRewardCommandHandlerProvider(GameSession session, ClassicCatalogProvider catalogProvider)
		{
			_session = session;
			_catalogProvider = catalogProvider;
		}

		public bool TryGetHandler(out AdRewardCommandHandler handler)
		{
			if (!_session.HasState || !_catalogProvider.IsLoaded)
			{
				handler = null;

				return false;
			}

			handler = new AdRewardCommandHandler(_session.State, _catalogProvider.Catalog.Gigs, _catalogProvider.Catalog.Ranks);

			return true;
		}
	}
}
