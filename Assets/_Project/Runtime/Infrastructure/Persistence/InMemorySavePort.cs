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
			SaveBankData bank = data.bank == null
				? null
				: new SaveBankData
				{
					depositBalanceCents = data.bank.depositBalanceCents,
					minimumBalanceThisMonthCents = data.bank.minimumBalanceThisMonthCents,
					lastInterestMonth = data.bank.lastInterestMonth
				};
			SaveHousingData housing = data.housing == null
				? null
				: new SaveHousingData
				{
					activeHousingId = data.housing.activeHousingId,
					monthlyRentMinor = data.housing.monthlyRentMinor,
					nextRentPaymentMinute = data.housing.nextRentPaymentMinute,
					ownedHousingIds = data.housing.ownedHousingIds == null
						? null
						: (string[])data.housing.ownedHousingIds.Clone()
				};
			SaveTransportData transport = data.transport == null
				? null
				: new SaveTransportData { activeTransportId = data.transport.activeTransportId };
			SaveBusinessData[] ownedBusinesses = null;

			if (data.ownedBusinesses != null)
			{
				ownedBusinesses = new SaveBusinessData[data.ownedBusinesses.Length];

				for (int index = 0; index < data.ownedBusinesses.Length; index++)
				{
					SaveBusinessData business = data.ownedBusinesses[index];
					ownedBusinesses[index] = business == null
						? null
						: new SaveBusinessData
						{
							businessId = business.businessId,
							level = business.level,
							ownerId = business.ownerId,
							acquiredAtMinute = business.acquiredAtMinute
						};
				}
			}

			SaveEquipmentData equipment = data.equipment == null
				? null
				: new SaveEquipmentData
				{
					ownedItemIds = data.equipment.ownedItemIds == null ? null : (string[])data.equipment.ownedItemIds.Clone(),
					equippedItemIds = data.equipment.equippedItemIds == null ? null : (string[])data.equipment.equippedItemIds.Clone()
				};
			SaveCourseProgressData[] courseProgress = null;

			if (data.courseProgress != null)
			{
				courseProgress = new SaveCourseProgressData[data.courseProgress.Length];

				for (int index = 0; index < data.courseProgress.Length; index++)
				{
					SaveCourseProgressData progress = data.courseProgress[index];
					courseProgress[index] = progress == null
						? null
						: new SaveCourseProgressData
						{
							courseId = progress.courseId,
							remainingMinutes = progress.remainingMinutes
						};
				}
			}

			SaveFinancialTransactionData[] financialTransactions = null;

			if (data.financialTransactions != null)
			{
				financialTransactions = new SaveFinancialTransactionData[data.financialTransactions.Length];

				for (int index = 0; index < data.financialTransactions.Length; index++)
				{
					SaveFinancialTransactionData transaction = data.financialTransactions[index];
					financialTransactions[index] = transaction == null
						? null
						: new SaveFinancialTransactionData
						{
							operationId = transaction.operationId,
							type = transaction.type,
							sourceKey = transaction.sourceKey,
							minute = transaction.minute,
							amountCents = transaction.amountCents,
							walletDeltaCents = transaction.walletDeltaCents,
							depositDeltaCents = transaction.depositDeltaCents
						};
				}
			}

			SaveTournamentCooldownData[] tournamentCooldowns = null;

			if (data.tournamentCooldowns != null)
			{
				tournamentCooldowns = new SaveTournamentCooldownData[data.tournamentCooldowns.Length];

				for (int index = 0; index < data.tournamentCooldowns.Length; index++)
				{
					SaveTournamentCooldownData cooldown = data.tournamentCooldowns[index];
					tournamentCooldowns[index] = cooldown == null
						? null
						: new SaveTournamentCooldownData
						{
							tournamentId = cooldown.tournamentId,
							lastWinMinute = cooldown.lastWinMinute
						};
				}
			}

			return new SaveData
			{
				schemaVersion = data.schemaVersion,
				contentVersion = data.contentVersion,
				gameSeed = data.gameSeed,
				rngState = data.rngState,
				pcRating = data.pcRating,
				currentRankId = data.currentRankId,
				completedCourseIds = data.completedCourseIds == null ? null : (string[])data.completedCourseIds.Clone(),
				tournamentWins = data.tournamentWins,
				hasEquipmentState = data.hasEquipmentState,
				hasCourseProgress = data.hasCourseProgress,
				ownedSoftwareIds = data.ownedSoftwareIds == null ? null : (string[])data.ownedSoftwareIds.Clone(),
				ownedGoodsIds = data.ownedGoodsIds == null ? null : (string[])data.ownedGoodsIds.Clone(),
				ownedCourseIds = data.ownedCourseIds == null ? null : (string[])data.ownedCourseIds.Clone(),
				courseProgress = courseProgress,
				clock = clock,
				character = character,
				wallet = wallet,
				bank = bank,
				financialTransactions = financialTransactions,
				tournamentCooldowns = tournamentCooldowns,
				tournamentRewardOperationIds = data.tournamentRewardOperationIds == null
					? null
					: (string[])data.tournamentRewardOperationIds.Clone(),
				processedOperationIds = data.processedOperationIds == null
					? null
					: (string[])data.processedOperationIds.Clone(),
				worldChoiceOperationIds = data.worldChoiceOperationIds == null
					? null
					: (string[])data.worldChoiceOperationIds.Clone(),
				equipment = equipment,
				housing = housing,
				transport = transport,
				ownedBusinesses = ownedBusinesses,
				corporationCreated = data.corporationCreated,
				corporationCreatedAtMinute = data.corporationCreatedAtMinute,
				adRewards = data.adRewards == null
					? null
					: new SaveAdRewardData
					{
						utcDay = data.adRewards.utcDay,
						count = data.adRewards.count,
						claimIds = data.adRewards.claimIds == null ? null : (string[])data.adRewards.claimIds.Clone()
					},
				businessIncome = data.businessIncome == null
					? null
					: new SaveBusinessIncomeData
					{
						closedPeriods = data.businessIncome.closedPeriods,
						elapsedMilliseconds = data.businessIncome.elapsedMilliseconds,
						grossUnits = data.businessIncome.grossUnits,
						upkeepUnits = data.businessIncome.upkeepUnits
					}
			};
		}
	}
}