using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CareerXP;
using RD.Save;
using UnityEngine;

namespace CareerXP.Infrastructure.Persistence
{
	public sealed class FileSavePort : ISavePort<SaveData>
	{
		private const string SlotId = "profile";

		private readonly string _saveDirectory;
		private readonly string _primaryPath;
		private readonly FileSaveStorage _storage;
		private readonly ISaveSerializer _serializer;
		private readonly SaveStore _store;
		private readonly SemaphoreSlim _operationGate = new SemaphoreSlim(1, 1);
		private bool _corruptPrimaryDetected;

		public FileSavePort(string saveDirectory)
		{
			_storage = new FileSaveStorage(saveDirectory);
			_saveDirectory = Path.GetFullPath(saveDirectory);
			_primaryPath = Path.Combine(_saveDirectory, SlotId + ".json");
			_serializer = new UnityJsonSaveSerializer();
			_store = new SaveStore(_storage, _serializer);
		}

		public async Task<SaveResult<SaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{
			await _operationGate.WaitAsync(cancellationToken);

			try
			{
				SaveResult<SaveData> result = await LoadCoreAsync(false, cancellationToken);
				_corruptPrimaryDetected = result.Status == SaveStatus.InvalidData && File.Exists(_primaryPath);

				return result;
			}
			finally
			{
				_operationGate.Release();
			}
		}

		public async Task<SaveResult<SaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
		{
			await _operationGate.WaitAsync(cancellationToken);

			try
			{
				return await LoadCoreAsync(true, cancellationToken);
			}
			finally
			{
				_operationGate.Release();
			}
		}

		public async Task<SaveResult<SaveData>> SaveAsync(
			SaveData data,
			CancellationToken cancellationToken = default
		)
		{
			await _operationGate.WaitAsync(cancellationToken);
			string corruptPrimaryPath = null;
			bool saveSucceeded = false;

			try
			{
				try
				{
					SaveDataValidator.Validate(data);

					if (_corruptPrimaryDetected && File.Exists(_primaryPath))
					{
						corruptPrimaryPath = Path.Combine(
							_saveDirectory,
							SlotId + ".corrupt." + Guid.NewGuid().ToString("N") + ".json");
						File.Move(_primaryPath, corruptPrimaryPath);
					}

					await _store.SaveAsync(SlotId, data, cancellationToken);
					saveSucceeded = true;
					_corruptPrimaryDetected = false;

					return SaveResult<SaveData>.Success(null);
				}
				catch (Exception exception) when (IsExpectedFailure(exception))
				{
					return CreateFailure(exception);
				}
				finally
				{
					if (!saveSucceeded && corruptPrimaryPath != null)
					{
						TryRestoreCorruptPrimary(corruptPrimaryPath);
					}
				}
			}
			finally
			{
				_operationGate.Release();
			}
		}

		public async Task<SaveResult<SaveData>> DeleteAsync(CancellationToken cancellationToken = default)
		{
			await _operationGate.WaitAsync(cancellationToken);

			try
			{
				try
				{
					await _store.DeleteAsync(SlotId, cancellationToken);
					_corruptPrimaryDetected = false;

					return SaveResult<SaveData>.Success(null);
				}
				catch (Exception exception) when (IsExpectedFailure(exception))
				{
					return CreateFailure(exception);
				}
			}
			finally
			{
				_operationGate.Release();
			}
		}

		private void TryRestoreCorruptPrimary(string corruptPrimaryPath)
		{
			if (File.Exists(_primaryPath) || !File.Exists(corruptPrimaryPath))
			{
				return;
			}

			try
			{
				File.Move(corruptPrimaryPath, _primaryPath);
			}
			catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
			{
			}
		}

		private async Task<SaveResult<SaveData>> LoadCoreAsync(
			bool loadBackup,
			CancellationToken cancellationToken
		)
		{
			try
			{
				string payload = loadBackup
					? await _storage.ReadBackupAsync(SlotId, cancellationToken)
					: await _storage.ReadAsync(SlotId, cancellationToken);

				await Awaitable.MainThreadAsync();
				cancellationToken.ThrowIfCancellationRequested();

				payload = SaveDataMigrator.Migrate(payload);
				SaveDataValidator.ValidatePayload(payload);
				SaveData data = _serializer.Deserialize<SaveData>(payload);
				SaveDataValidator.Validate(data);

				return SaveResult<SaveData>.Success(data);
			}
			catch (Exception exception) when (IsExpectedFailure(exception))
			{
				return CreateFailure(exception);
			}
		}

		private static bool IsExpectedFailure(Exception exception)
		{
			return exception is FileNotFoundException
				|| exception is InvalidSaveDataException
				|| exception is NotSupportedException
				|| exception is ArgumentException
				|| exception is IOException
				|| exception is UnauthorizedAccessException;
		}

		private static SaveResult<SaveData> CreateFailure(Exception exception)
		{
			if (exception is FileNotFoundException)
			{
				return SaveResult<SaveData>.Failure(SaveStatus.NotFound);
			}

			if (exception is InvalidSaveDataException || exception is ArgumentException)
			{
				return SaveResult<SaveData>.Failure(SaveStatus.InvalidData);
			}

			if (exception is NotSupportedException)
			{
				return SaveResult<SaveData>.Failure(SaveStatus.Unavailable);
			}

			return SaveResult<SaveData>.Failure(SaveStatus.Failed);
		}
	}
}