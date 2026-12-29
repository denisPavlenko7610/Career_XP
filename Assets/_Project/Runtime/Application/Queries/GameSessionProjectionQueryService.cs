using System;

namespace CareerXP
{
	public sealed class GameSessionProjectionQueryService
	{
		private readonly GameSession _session;
		private readonly Func<ContentCatalog<ActionDefinition>> _getActions;
		private readonly Func<ClassicCatalog> _getClassicCatalog;
		private readonly Func<WorldMarket> _getMarket;

		public GameSessionProjectionQueryService(GameSession session, ContentCatalog<ActionDefinition> actions)
			: this(session, () => actions)
		{
		}

		public GameSessionProjectionQueryService(GameSession session, Func<ContentCatalog<ActionDefinition>> getActions)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_getActions = getActions ?? throw new ArgumentNullException(nameof(getActions));
		}

		public GameSessionProjectionQueryService(GameSession session, ClassicCatalog catalog)
			: this(session, () => catalog)
		{
		}

		public GameSessionProjectionQueryService(
			GameSession session,
			Func<ClassicCatalog> getClassicCatalog,
			Func<WorldMarket> getMarket = null)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_getClassicCatalog = getClassicCatalog ?? throw new ArgumentNullException(nameof(getClassicCatalog));
			_getMarket = getMarket;
		}

		public bool TryGetProjection(out GameSessionProjection projection)
		{
			if (!_session.HasState)
			{
				projection = null;

				return false;
			}

			GameState state = _session.State;
			Guid sessionId = _session.SessionId;
			long revision = _session.Revision;
			ClassicCatalog catalog = _getClassicCatalog == null ? null : _getClassicCatalog();
			ContentCatalog<ActionDefinition> actions = catalog == null
				? _getActions == null ? null : _getActions()
				: catalog.Actions;

			if (actions == null)
			{
				projection = null;

				return false;
			}

			WorldMarket market = catalog == null || _getMarket == null ? null : _getMarket();
			GameSnapshot snapshot = new GameSnapshot(state.Capture(), sessionId, revision, market);
			ActionQueryService actionQuery = catalog == null
				? new ActionQueryService(state, actions)
				: new ActionQueryService(
					state,
					actions,
					catalog.Rest,
					catalog.Housing,
					catalog.Transports,
					catalog.Ranks);
			BankAccountSnapshot bankSnapshot = state.Bank.Capture();
			GameTime currentTime = state.Clock.Now;
			long nextInterestMonth = currentTime.Month + 1;
			BankProjection bank = new BankProjection(
				state.Character.Wallet.Balance,
				bankSnapshot.DepositBalance,
				bankSnapshot.MinimumBalanceThisMonth,
				BankAccount.CalculateMonthlyInterest(bankSnapshot.MinimumBalanceThisMonth),
				nextInterestMonth);
			CareerWorkProjection careerWork = catalog == null
				? null
				: new CareerWorkProjectionQueryService(state, catalog.Ranks, catalog.Gigs, catalog.Transports, market).GetProjection();
			PcEquipmentProjection pcEquipment = catalog == null || state.Equipment == null
				? null
				: new PcEquipmentProjectionQueryService(state, catalog.Equipment, catalog.Presets, market).GetProjection();
			SoftwareProjection software = catalog == null || state.Software == null || careerWork == null
				? null
				: new SoftwareProjectionQueryService(state, catalog.Software, careerWork, market).GetProjection();
			LearningProjection learning = catalog == null
				? null
				: new LearningProjectionQueryService(state, catalog.Education, catalog.Courses, catalog.Ranks, market).GetProjection();
			FoodRestProjection foodRest = catalog == null
				? null
				: new FoodRestProjectionQueryService(state, catalog, market).GetProjection();
			TournamentProjection tournaments = catalog == null
				? null
				: new TournamentProjectionQueryService(state, catalog.Tournaments, catalog.QuizQuestions).GetProjection();
			PropertyProjection property = catalog == null
				? null
				: new PropertyProjectionQueryService(state, catalog.Housing, catalog.Transports, market).GetProjection();
			BusinessProjection business = catalog == null
				? null
				: new BusinessProjectionQueryService(state, catalog.Businesses, catalog.Ranks, market).GetProjection();
			WorldProjection world = market == null
				? null
				: new WorldProjectionQueryService(state, catalog.Ranks, market).GetProjection();
			GoodsProjection goods = catalog == null
				? null
				: new GoodsProjectionQueryService(state, catalog.Goods, market).GetProjection();
			GameSessionProjection result = new GameSessionProjection(
				snapshot,
				actionQuery.GetActions(),
				bank,
				careerWork,
				pcEquipment,
				software,
				learning,
				foodRest,
				tournaments,
				property,
				business,
				world,
				goods);

			if (!ReferenceEquals(_session.State, state) || _session.SessionId != sessionId || _session.Revision != revision)
			{
				projection = null;

				return false;
			}

			projection = result;

			return true;
		}
	}
}