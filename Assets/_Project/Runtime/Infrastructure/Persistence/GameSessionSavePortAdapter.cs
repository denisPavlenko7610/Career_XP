using System;
using System.Collections.Generic;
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

		public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
		{

			return LoadCoreAsync(false, cancellationToken);
		}

		public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
		{

			return LoadCoreAsync(true, cancellationToken);
		}

		private async Task<SaveResult<GameSessionSaveData>> LoadCoreAsync(bool loadBackup, CancellationToken cancellationToken)
		{
			SaveResult<SaveData> result = loadBackup
				? await _savePort.LoadBackupAsync(cancellationToken)
				: await _savePort.LoadAsync(cancellationToken);

			if (!result.Succeeded)
			{

				return SaveResult<GameSessionSaveData>.Failure(result.Status);
			}

			SaveData data = result.Data;

			if (data == null || data.clock == null || data.character == null || data.wallet == null || data.bank == null || data.housing == null || data.transport == null || data.adRewards == null || data.businessIncome == null)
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
			ContentId[] completedCourseIds = new ContentId[data.completedCourseIds.Length];

			for (int index = 0; index < data.completedCourseIds.Length; index++)
			{
				completedCourseIds[index] = ContentId.Create(data.completedCourseIds[index]);
			}

			CareerProgressionSnapshot career = new CareerProgressionSnapshot(
				ContentId.Create(data.currentRankId),
				completedCourseIds,
				data.tournamentWins,
				ToTournamentCooldownSnapshots(data.tournamentCooldowns),
				data.tournamentRewardOperationIds);
			PcEquipmentSnapshot equipment = !data.hasEquipmentState
				? null
				: new PcEquipmentSnapshot(ToContentIds(data.equipment.ownedItemIds), ToContentIds(data.equipment.equippedItemIds));
			SoftwareSnapshot software = new SoftwareSnapshot(ToContentIds(data.ownedSoftwareIds));
			ContentId[] ownedCourseIds = ToContentIds(data.ownedCourseIds);
			CourseSnapshot courses = data.hasCourseProgress
				? new CourseSnapshot(ownedCourseIds, ToCourseProgressSnapshots(data.courseProgress))
				: new CourseSnapshot(ownedCourseIds);
			BankAccountSnapshot bank = new BankAccountSnapshot(
				Money.FromCents(data.bank.depositBalanceCents),
				Money.FromCents(data.bank.minimumBalanceThisMonthCents),
				data.bank.lastInterestMonth);
			FinancialJournalSnapshot financialJournal = ToFinancialJournalSnapshot(data.financialTransactions);
			HousingSnapshot housing = new HousingSnapshot(
				ContentId.Create(data.housing.activeHousingId),
				data.housing.monthlyRentMinor,
				data.housing.nextRentPaymentMinute,
				ToContentIds(data.housing.ownedHousingIds));
			TransportSnapshot transport = new TransportSnapshot(
				string.IsNullOrEmpty(data.transport.activeTransportId) ? (ContentId?)null : ContentId.Create(data.transport.activeTransportId));
			BusinessSnapshot businesses = new BusinessSnapshot(ToBusinessOwnershipSnapshots(data.ownedBusinesses));
			CorporationSnapshot corporation = new CorporationSnapshot(data.corporationCreated, data.corporationCreatedAtMinute);

			GameSessionSaveData sessionData = new GameSessionSaveData(
				data.contentVersion,
				data.gameSeed,
				character,
				data.clock.totalMinutes,
				data.rngState,
				data.pcRating,
				career,
				equipment,
				software,
				courses,
				bank,
				financialJournal,
				housing,
				transport,
				businesses,
				corporation,
				ToProcessedOperationIds(data.processedOperationIds),
				new AdRewardSnapshot(data.adRewards.utcDay, data.adRewards.count, ToProcessedOperationIds(data.adRewards.claimIds)),
				new BusinessIncomeSnapshot(
					data.businessIncome.closedPeriods,
					data.businessIncome.elapsedMilliseconds,
					data.businessIncome.grossUnits,
					data.businessIncome.upkeepUnits),
				new GoodsSnapshot(ToContentIds(data.ownedGoodsIds)),
				ToProcessedOperationIds(data.worldChoiceOperationIds));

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
				currentRankId = data.Career.CurrentRankId.Value,
				completedCourseIds = ToCourseIdStrings(data.Career),
				hasEquipmentState = data.Equipment != null,
				equipment = data.Equipment != null
					? new SaveEquipmentData
					{
						ownedItemIds = ToEquipmentIdStrings(data.Equipment.OwnedItemIds),
						equippedItemIds = ToEquipmentIdStrings(data.Equipment.EquippedItemIds)
					}
					: null,
				ownedSoftwareIds = ToSoftwareIdStrings(data.Software),
				ownedGoodsIds = ToGoodsIdStrings(data.Goods),
				ownedCourseIds = ToOwnedCourseIdStrings(data.Courses),
				hasCourseProgress = data.Courses != null && data.Courses.HasStudyProgress,
				courseProgress = ToCourseProgressData(data.Courses),
				tournamentWins = data.Career.TournamentWins,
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
				},
				bank = new SaveBankData
				{
					depositBalanceCents = data.Bank.DepositBalance.Cents,
					minimumBalanceThisMonthCents = data.Bank.MinimumBalanceThisMonth.Cents,
					lastInterestMonth = data.Bank.LastInterestMonth
				},
				financialTransactions = ToFinancialTransactionData(data.FinancialJournal),
				tournamentCooldowns = ToTournamentCooldownData(data.Career),
				tournamentRewardOperationIds = ToTournamentRewardOperationIds(data.Career),
				processedOperationIds = ToProcessedOperationIdStrings(data.ProcessedOperationIds),
				worldChoiceOperationIds = ToProcessedOperationIdStrings(data.WorldChoiceOperationIds),
				housing = new SaveHousingData
				{
					activeHousingId = data.Housing.ActiveHousingId.Value,
					monthlyRentMinor = data.Housing.MonthlyRentMinor,
					nextRentPaymentMinute = data.Housing.NextRentPaymentMinute,
					ownedHousingIds = ToHousingIdStrings(data.Housing)
				},
				transport = new SaveTransportData
				{
					activeTransportId = data.Transport.ActiveTransportId.HasValue
						? data.Transport.ActiveTransportId.Value.Value
						: string.Empty
				},
				ownedBusinesses = ToBusinessData(data.Businesses),
				corporationCreated = data.Corporation.IsCreated,
				corporationCreatedAtMinute = data.Corporation.CreatedAtMinute,
				adRewards = new SaveAdRewardData
				{
					utcDay = data.AdRewards.UtcDay,
					count = data.AdRewards.Count,
					claimIds = ToProcessedOperationIdStrings(data.AdRewards.ClaimIds)
				},
				businessIncome = new SaveBusinessIncomeData
				{
					closedPeriods = data.BusinessIncome.ClosedPeriods,
					elapsedMilliseconds = data.BusinessIncome.ElapsedMilliseconds,
					grossUnits = data.BusinessIncome.GrossUnits,
					upkeepUnits = data.BusinessIncome.UpkeepUnits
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

		private static string[] ToCourseIdStrings(CareerProgressionSnapshot career)
		{
			string[] courseIds = new string[career.CompletedCourseIds.Count];

			for (int index = 0; index < career.CompletedCourseIds.Count; index++)
			{
				courseIds[index] = career.CompletedCourseIds[index].Value;
			}

			return courseIds;
		}

		private static string[] ToTournamentRewardOperationIds(CareerProgressionSnapshot career)
		{
			string[] operationIds = new string[career.TournamentRewardOperationIds.Count];

			for (int index = 0; index < career.TournamentRewardOperationIds.Count; index++)
			{
				operationIds[index] = career.TournamentRewardOperationIds[index];
			}

			return operationIds;
		}

		private static Guid[] ToProcessedOperationIds(string[] operationIds)
		{
			Guid[] result = new Guid[operationIds.Length];

			for (int index = 0; index < operationIds.Length; index++)
			{
				result[index] = Guid.ParseExact(operationIds[index], "N");
			}

			return result;
		}

		private static string[] ToProcessedOperationIdStrings(IReadOnlyList<Guid> operationIds)
		{
			string[] result = new string[operationIds.Count];

			for (int index = 0; index < operationIds.Count; index++)
			{
				result[index] = operationIds[index].ToString("N");
			}

			return result;
		}

		private static ContentId[] ToContentIds(string[] itemIds)
		{
			ContentId[] ids = new ContentId[itemIds.Length];

			for (int index = 0; index < itemIds.Length; index++)
			{
				ids[index] = ContentId.Create(itemIds[index]);
			}

			return ids;
		}

		private static string[] ToHousingIdStrings(HousingSnapshot housing)
		{
			string[] ids = new string[housing.OwnedHousingIds.Count];

			for (int index = 0; index < housing.OwnedHousingIds.Count; index++)
			{
				ids[index] = housing.OwnedHousingIds[index].Value;
			}

			return ids;
		}

		private static BusinessOwnershipSnapshot[] ToBusinessOwnershipSnapshots(SaveBusinessData[] businesses)
		{
			BusinessOwnershipSnapshot[] snapshots = new BusinessOwnershipSnapshot[businesses.Length];

			for (int index = 0; index < businesses.Length; index++)
			{
				SaveBusinessData business = businesses[index];
				snapshots[index] = new BusinessOwnershipSnapshot(
					ContentId.Create(business.businessId),
					business.level,
					ContentId.Create(business.ownerId),
					business.acquiredAtMinute);
			}

			return snapshots;
		}

		private static SaveBusinessData[] ToBusinessData(BusinessSnapshot businesses)
		{
			SaveBusinessData[] saveData = new SaveBusinessData[businesses.OwnedBusinesses.Count];

			for (int index = 0; index < businesses.OwnedBusinesses.Count; index++)
			{
				BusinessOwnershipSnapshot business = businesses.OwnedBusinesses[index];
				saveData[index] = new SaveBusinessData
				{
					businessId = business.BusinessId.Value,
					level = business.Level,
					ownerId = business.OwnerId.Value,
					acquiredAtMinute = business.AcquiredAtMinute
				};
			}

			return saveData;
		}

		private static string[] ToEquipmentIdStrings(IReadOnlyList<ContentId> itemIds)
		{
			string[] ids = new string[itemIds.Count];

			for (int index = 0; index < itemIds.Count; index++)
			{
				ids[index] = itemIds[index].Value;
			}

			return ids;
		}

		private static string[] ToSoftwareIdStrings(SoftwareSnapshot software)
		{
			if (software == null)
			{
				return new string[0];
			}

			string[] ids = new string[software.OwnedSoftwareIds.Count];

			for (int index = 0; index < software.OwnedSoftwareIds.Count; index++)
			{
				ids[index] = software.OwnedSoftwareIds[index].Value;
			}

			return ids;
		}

		private static string[] ToGoodsIdStrings(GoodsSnapshot goods)
		{
			string[] ids = new string[goods.OwnedGoodsIds.Count];

			for (int index = 0; index < goods.OwnedGoodsIds.Count; index++)
			{
				ids[index] = goods.OwnedGoodsIds[index].Value;
			}

			return ids;
		}

		private static string[] ToOwnedCourseIdStrings(CourseSnapshot courses)
		{
			if (courses == null)
			{
				return new string[0];
			}

			string[] ids = new string[courses.OwnedCourseIds.Count];

			for (int index = 0; index < courses.OwnedCourseIds.Count; index++)
			{
				ids[index] = courses.OwnedCourseIds[index].Value;
			}

			return ids;
		}

		private static CourseProgressSnapshot[] ToCourseProgressSnapshots(SaveCourseProgressData[] progressData)
		{
			CourseProgressSnapshot[] progress = new CourseProgressSnapshot[progressData.Length];

			for (int index = 0; index < progressData.Length; index++)
			{
				progress[index] = new CourseProgressSnapshot(
					ContentId.Create(progressData[index].courseId),
					progressData[index].remainingMinutes);
			}

			return progress;
		}

		private static SaveCourseProgressData[] ToCourseProgressData(CourseSnapshot courses)
		{
			if (courses == null || !courses.HasStudyProgress)
			{
				return new SaveCourseProgressData[0];
			}

			SaveCourseProgressData[] progress = new SaveCourseProgressData[courses.StudyProgress.Count];

			for (int index = 0; index < courses.StudyProgress.Count; index++)
			{
				CourseProgressSnapshot courseProgress = courses.StudyProgress[index];
				progress[index] = new SaveCourseProgressData
				{
					courseId = courseProgress.CourseId.Value,
					remainingMinutes = courseProgress.RemainingMinutes
				};
			}

			return progress;
		}

		private static FinancialJournalSnapshot ToFinancialJournalSnapshot(SaveFinancialTransactionData[] transactionData)
		{
			FinancialTransactionSnapshot[] entries = new FinancialTransactionSnapshot[transactionData.Length];

			for (int index = 0; index < transactionData.Length; index++)
			{
				SaveFinancialTransactionData entry = transactionData[index];
				entries[index] = new FinancialTransactionSnapshot(
					entry.operationId,
					(FinancialTransactionType)entry.type,
					entry.sourceKey,
					entry.minute,
					entry.amountCents,
					entry.walletDeltaCents,
					entry.depositDeltaCents);
			}

			return new FinancialJournalSnapshot(entries);
		}

		private static TournamentCooldownSnapshot[] ToTournamentCooldownSnapshots(SaveTournamentCooldownData[] cooldownData)
		{
			TournamentCooldownSnapshot[] cooldowns = new TournamentCooldownSnapshot[cooldownData.Length];

			for (int index = 0; index < cooldownData.Length; index++)
			{
				SaveTournamentCooldownData cooldown = cooldownData[index];
				cooldowns[index] = new TournamentCooldownSnapshot(ContentId.Create(cooldown.tournamentId), cooldown.lastWinMinute);
			}

			return cooldowns;
		}

		private static SaveTournamentCooldownData[] ToTournamentCooldownData(CareerProgressionSnapshot career)
		{
			SaveTournamentCooldownData[] cooldowns = new SaveTournamentCooldownData[career.TournamentCooldowns.Count];

			for (int index = 0; index < career.TournamentCooldowns.Count; index++)
			{
				TournamentCooldownSnapshot cooldown = career.TournamentCooldowns[index];
				cooldowns[index] = new SaveTournamentCooldownData
				{
					tournamentId = cooldown.TournamentId.Value,
					lastWinMinute = cooldown.LastWinMinute
				};
			}

			return cooldowns;
		}

		private static SaveFinancialTransactionData[] ToFinancialTransactionData(FinancialJournalSnapshot journal)
		{
			SaveFinancialTransactionData[] entries = new SaveFinancialTransactionData[journal.Entries.Count];

			for (int index = 0; index < journal.Entries.Count; index++)
			{
				FinancialTransactionSnapshot entry = journal.Entries[index];
				entries[index] = new SaveFinancialTransactionData
				{
					operationId = entry.OperationId,
					type = (int)entry.Type,
					sourceKey = entry.SourceKey,
					minute = entry.Minute,
					amountCents = entry.AmountCents,
					walletDeltaCents = entry.WalletDeltaCents,
					depositDeltaCents = entry.DepositDeltaCents
				};
			}

			return entries;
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