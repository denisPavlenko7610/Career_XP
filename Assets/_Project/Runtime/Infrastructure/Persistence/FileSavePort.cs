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

		private readonly FileSaveStorage _storage;
		private readonly ISaveSerializer _serializer;
		private readonly SaveStore _store;

		public FileSavePort(string saveDirectory)
		{
			_storage = new FileSaveStorage(saveDirectory);
			_serializer = new UnityJsonSaveSerializer();
			_store = new SaveStore(_storage, _serializer);
		}

		public Task<SaveResult<SaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{
			return LoadCoreAsync(false, cancellationToken);
		}

		public Task<SaveResult<SaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
		{
			return LoadCoreAsync(true, cancellationToken);
		}

		public async Task<SaveResult<SaveData>> SaveAsync(
			SaveData data,
			CancellationToken cancellationToken = default
		)
		{
			try
			{
				SaveDataValidator.Validate(data);
				await _store.SaveAsync(SlotId, data, cancellationToken);

				return SaveResult<SaveData>.Success(null);
			}
			catch (Exception exception) when (IsExpectedFailure(exception))
			{
				return CreateFailure(exception);
			}
		}

		public async Task<SaveResult<SaveData>> DeleteAsync(CancellationToken cancellationToken = default)
		{
			try
			{
				await _store.DeleteAsync(SlotId, cancellationToken);

				return SaveResult<SaveData>.Success(null);
			}
			catch (Exception exception) when (IsExpectedFailure(exception))
			{
				return CreateFailure(exception);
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