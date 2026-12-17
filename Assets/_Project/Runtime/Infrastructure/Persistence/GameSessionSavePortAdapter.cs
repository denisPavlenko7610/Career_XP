using System;
using System.Threading;
using System.Threading.Tasks;
using CareerXP;
using RD.Save;

namespace CareerXP.Infrastructure.Persistence
{
	public sealed class GameSessionSavePortAdapter : IGameSessionSavePort
	{
		private readonly ISavePort<SaveData> _savePort;

		public GameSessionSavePortAdapter(ISavePort<SaveData> savePort)
		{
			_savePort = savePort ?? throw new ArgumentNullException(nameof(savePort));
		}

		public async Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{
			SaveResult<SaveData> result = await _savePort.LoadAsync(cancellationToken);

			if (!result.Succeeded)
			{
				return SaveResult<GameSessionSaveData>.Failure(result.Status);
			}

			SaveData data = result.Data;

			if (data == null || data.clock == null || data.character == null || data.wallet == null)
			{
				return SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			}

			try
			{
				SaveDataValidator.Validate(data);
			}
			catch (InvalidSaveDataException)
			{
				return SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			}

			CharacterSnapshot character = new CharacterSnapshot(
				Money.FromCents(data.wallet.balanceCents),
				data.character.xp,
				data.character.karma,
				data.character.satiety,
				data.character.satietyRemainder,
				data.character.energy);

			GameSessionSaveData sessionData = new GameSessionSaveData(
				data.contentVersion,
				data.gameSeed,
				character,
				data.clock.totalMinutes,
				data.rngState,
				data.pcRating);

			return SaveResult<GameSessionSaveData>.Success(sessionData);
		}

		public async Task<SaveResult<GameSessionSaveData>> SaveAsync(
			GameSessionSaveData data,
			CancellationToken cancellationToken = default
		)
		{
			if (data == null)
			{
				return SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			}

			SaveData saveData = new SaveData
			{
				contentVersion = data.ContentVersion,
				gameSeed = data.GameSeed,
				rngState = data.RandomState,
				pcRating = data.PcRating,
				clock = new SaveClockData
				{
					totalMinutes = data.TotalMinutes
				},
				character = new SaveCharacterData
				{
					xp = data.Character.Xp,
					karma = data.Character.Karma,
					satiety = data.Character.Satiety,
					satietyRemainder = data.Character.SatietyRemainder,
					energy = data.Character.Energy
				},
				wallet = new SaveWalletData
				{
					balanceCents = data.Character.Money.Cents
				}
			};

			try
			{
				SaveDataValidator.Validate(saveData);
			}
			catch (InvalidSaveDataException)
			{
				return SaveResult<GameSessionSaveData>.Failure(SaveStatus.InvalidData);
			}

			SaveResult<SaveData> result = await _savePort.SaveAsync(saveData, cancellationToken);

			return result.Succeeded
				? SaveResult<GameSessionSaveData>.Success(null)
				: SaveResult<GameSessionSaveData>.Failure(result.Status);
		}

		public async Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
		{
			SaveResult<SaveData> result = await _savePort.DeleteAsync(cancellationToken);

			return result.Succeeded
				? SaveResult<GameSessionSaveData>.Success(null)
				: SaveResult<GameSessionSaveData>.Failure(result.Status);
		}
	}
}