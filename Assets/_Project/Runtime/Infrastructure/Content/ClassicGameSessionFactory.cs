using System;
using System.Threading;
using System.Threading.Tasks;
using CareerXP;

namespace CareerXP.Infrastructure.Content
{
	public sealed class ClassicGameSessionFactory : IGameSessionFactory
	{
		private readonly ICatalogTextSource _source;

		public ClassicGameSessionFactory(ICatalogTextSource source)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public async Task<GameSessionState> CreateNewAsync(long seed, CancellationToken cancellationToken = default)
		{
			SessionDefinitions definitions = await LoadDefinitionsAsync(cancellationToken);
			GameState state = GameState.StartNew(definitions.Starting, definitions.Needs, definitions.Calendar, seed);

			return new GameSessionState(state, seed, definitions.ContentVersion);
		}

		public async Task<GameSessionState> RestoreAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
		{
			if (data == null)
			{
				throw new ArgumentNullException(nameof(data));
			}

			SessionDefinitions definitions = await LoadDefinitionsAsync(cancellationToken);
			GameState state = GameState.StartNew(definitions.Starting, definitions.Needs, definitions.Calendar, data.GameSeed);
			state.Restore(new GameStateSnapshot(data.Character, data.TotalMinutes, data.RandomState, data.PcRating));

			return new GameSessionState(state, data.GameSeed, data.ContentVersion);
		}

		private async Task<SessionDefinitions> LoadDefinitionsAsync(CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			string balanceText = await _source.ReadTextAsync(StartingConfigLoader.BalancePath);
			cancellationToken.ThrowIfCancellationRequested();
			string contentVersionText = await _source.ReadTextAsync(ContentVersionLoader.Path);
			cancellationToken.ThrowIfCancellationRequested();

			StartingConfig starting = StartingConfigLoader.Load(path => balanceText);
			NeedsConfig needs = NeedsConfigLoader.Load(path => balanceText);
			GameCalendar calendar = GameCalendarLoader.Load(path => balanceText);
			int contentVersion = ContentVersionLoader.Load(contentVersionText);

			return new SessionDefinitions(starting, needs, calendar, contentVersion);
		}

		private readonly struct SessionDefinitions
		{
			public SessionDefinitions(StartingConfig starting, NeedsConfig needs, GameCalendar calendar, int contentVersion)
			{
				Starting = starting;
				Needs = needs;
				Calendar = calendar;
				ContentVersion = contentVersion;
			}

			public StartingConfig Starting { get; }

			public NeedsConfig Needs { get; }

			public GameCalendar Calendar { get; }

			public int ContentVersion { get; }
		}
	}
}