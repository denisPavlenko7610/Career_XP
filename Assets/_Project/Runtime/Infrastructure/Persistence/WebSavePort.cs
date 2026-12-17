using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CareerXP;
using RD.Save;

namespace CareerXP.Infrastructure.Persistence
{
	public sealed class WebSavePort : ISavePort<SaveData>
	{
		private const int EnvelopeSchemaVersion = 1;
		private readonly IWebSaveStorage _storage;
		private readonly ISaveSerializer _serializer;

		public WebSavePort(IWebSaveStorage storage)
			: this(storage, new UnityJsonSaveSerializer())
		{
		}

		public WebSavePort(IWebSaveStorage storage, ISaveSerializer serializer)
		{
			_storage = storage ?? throw new ArgumentNullException(nameof(storage));
			_serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
		}

		public Task<SaveResult<SaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			return Task.FromResult(Load(false));
		}

		public Task<SaveResult<SaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			return Task.FromResult(Load(true));
		}

		public Task<SaveResult<SaveData>> SaveAsync(SaveData data, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			return Task.FromResult(Save(data));
		}

		public Task<SaveResult<SaveData>> DeleteAsync(CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return Task.FromCanceled<SaveResult<SaveData>>(cancellationToken);
			}

			SaveStatus status = _storage.Delete();

			return Task.FromResult(status == SaveStatus.Succeeded
				? SaveResult<SaveData>.Success(null)
				: SaveResult<SaveData>.Failure(status));
		}

		private SaveResult<SaveData> Load(bool loadBackup)
		{
			SaveStatus readStatus = _storage.Read(out string storedPayload);

			if (readStatus != SaveStatus.Succeeded)
			{
				return SaveResult<SaveData>.Failure(readStatus);
			}

			try
			{
				WebSaveEnvelope envelope = DeserializeEnvelope(storedPayload);
				string payload = loadBackup ? envelope.backup : envelope.primary;

				if (string.IsNullOrWhiteSpace(payload))
				{
					return SaveResult<SaveData>.Failure(SaveStatus.NotFound);
				}

				return SaveResult<SaveData>.Success(DeserializeSave(payload));
			}
			catch (Exception exception) when (IsInvalidData(exception))
			{
				return SaveResult<SaveData>.Failure(SaveStatus.InvalidData);
			}
		}

		private SaveResult<SaveData> Save(SaveData data)
		{
			string payload;

			try
			{
				SaveDataValidator.Validate(data);
				payload = _serializer.Serialize(data);
				SaveDataValidator.ValidatePayload(payload);
			}
			catch (Exception exception) when (IsInvalidData(exception))
			{
				return SaveResult<SaveData>.Failure(SaveStatus.InvalidData);
			}

			SaveStatus readStatus = _storage.Read(out string storedPayload);
			WebSaveEnvelope current = null;

			if (readStatus == SaveStatus.Succeeded)
			{
				try
				{
					current = DeserializeEnvelope(storedPayload);

					if (!string.IsNullOrWhiteSpace(current.primary))
					{
						DeserializeSave(current.primary);
					}
				}
				catch (Exception exception) when (IsInvalidData(exception))
				{
					return SaveResult<SaveData>.Failure(SaveStatus.InvalidData);
				}
			}
			else if (readStatus != SaveStatus.NotFound)
			{
				return SaveResult<SaveData>.Failure(readStatus);
			}

			string backup = current == null
				? null
				: string.IsNullOrWhiteSpace(current.primary) ? current.backup : current.primary;
			WebSaveEnvelope next = new WebSaveEnvelope
			{
				schemaVersion = EnvelopeSchemaVersion,
				primary = payload,
				backup = backup ?? string.Empty
			};
			string nextPayload = _serializer.Serialize(next);
			SaveStatus writeStatus = _storage.Write(nextPayload);

			return writeStatus == SaveStatus.Succeeded
				? SaveResult<SaveData>.Success(null)
				: SaveResult<SaveData>.Failure(writeStatus);
		}

		private WebSaveEnvelope DeserializeEnvelope(string payload)
		{
			using (JsonDocument document = JsonDocument.Parse(payload))
			{
				JsonElement root = document.RootElement;

				if (root.ValueKind != JsonValueKind.Object
					|| !root.TryGetProperty("schemaVersion", out JsonElement schemaVersion)
					|| !schemaVersion.TryGetInt32(out int version)
					|| version != EnvelopeSchemaVersion
					|| !root.TryGetProperty("primary", out JsonElement primary)
					|| !IsStringOrNull(primary)
					|| !root.TryGetProperty("backup", out JsonElement backup)
					|| !IsStringOrNull(backup))
				{
					throw new InvalidSaveDataException("The browser save envelope is invalid.");
				}
			}

			WebSaveEnvelope envelope = _serializer.Deserialize<WebSaveEnvelope>(payload);

			if (envelope == null || string.IsNullOrWhiteSpace(envelope.primary) && string.IsNullOrWhiteSpace(envelope.backup))
			{
				throw new InvalidSaveDataException("The browser save envelope contains no save data.");
			}

			return envelope;
		}

		private SaveData DeserializeSave(string payload)
		{
			string migratedPayload = SaveDataMigrator.Migrate(payload);
			SaveDataValidator.ValidatePayload(migratedPayload);
			SaveData data = _serializer.Deserialize<SaveData>(migratedPayload);
			SaveDataValidator.Validate(data);

			return data;
		}

		private static bool IsStringOrNull(JsonElement value)
		{
			return value.ValueKind == JsonValueKind.String || value.ValueKind == JsonValueKind.Null;
		}

		private static bool IsInvalidData(Exception exception)
		{
			return exception is InvalidSaveDataException
				|| exception is JsonException
				|| exception is ArgumentException
				|| exception is NotSupportedException;
		}
	}

	[Serializable]
	public sealed class WebSaveEnvelope
	{
		public int schemaVersion;
		public string primary;
		public string backup;
	}
}