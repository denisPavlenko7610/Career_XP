using System.Threading;
using System.Threading.Tasks;
using CareerXP;
using RD.Save;

namespace CareerXP.Infrastructure.Persistence
{
	public sealed class InMemorySavePort : ISavePort<SaveData>
	{
		private SaveData _primary;
		private SaveData _backup;

		public Task<SaveResult<SaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			if (_primary == null)
			{
				return Task.FromResult(SaveResult<SaveData>.Failure(SaveStatus.NotFound));
			}

			return Task.FromResult(SaveResult<SaveData>.Success(Clone(_primary)));
		}

		public Task<SaveResult<SaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			if (_backup == null)
			{
				return Task.FromResult(SaveResult<SaveData>.Failure(SaveStatus.NotFound));
			}

			return Task.FromResult(SaveResult<SaveData>.Success(Clone(_backup)));
		}

		public Task<SaveResult<SaveData>> SaveAsync(SaveData data, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			if (data == null)
			{
				return Task.FromResult(SaveResult<SaveData>.Failure(SaveStatus.InvalidData));
			}

			try
			{
				SaveDataValidator.Validate(data);
			}
			catch (InvalidSaveDataException)
			{
				return Task.FromResult(SaveResult<SaveData>.Failure(SaveStatus.InvalidData));
			}

			if (_primary != null)
			{
				_backup = Clone(_primary);
			}

			_primary = Clone(data);

			return Task.FromResult(SaveResult<SaveData>.Success(null));
		}

		public Task<SaveResult<SaveData>> DeleteAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			_primary = null;
			_backup = null;

			return Task.FromResult(SaveResult<SaveData>.Success(null));
		}

		private static SaveData Clone(SaveData data)
		{
			SaveClockData clock = data.clock == null
				? null
				: new SaveClockData { totalMinutes = data.clock.totalMinutes };
			SaveCharacterData character = data.character == null
				? null
				: new SaveCharacterData
				{
					xp = data.character.xp,
					karma = data.character.karma,
					satiety = data.character.satiety,
					satietyRemainder = data.character.satietyRemainder,
					energy = data.character.energy
				};
			SaveWalletData wallet = data.wallet == null
				? null
				: new SaveWalletData { balanceCents = data.wallet.balanceCents };

			return new SaveData
			{
				schemaVersion = data.schemaVersion,
				contentVersion = data.contentVersion,
				gameSeed = data.gameSeed,
				rngState = data.rngState,
				pcRating = data.pcRating,
				clock = clock,
				character = character,
				wallet = wallet
			};
		}
	}
}