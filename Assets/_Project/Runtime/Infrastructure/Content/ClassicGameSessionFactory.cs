using System;
using System.Threading;
using System.Threading.Tasks;
using CareerXP;

namespace CareerXP.Infrastructure.Content
{
	public sealed class ClassicGameSessionFactory : IGameSessionFactory
	{
		private readonly ICatalogTextSource _source;
		private readonly ClassicCatalogProvider _catalogProvider;

		public ClassicGameSessionFactory(ICatalogTextSource source, ClassicCatalogProvider catalogProvider)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
			_catalogProvider = catalogProvider ?? throw new ArgumentNullException(nameof(catalogProvider));
		}

		public async Task<GameSessionState> CreateNewAsync(long seed, CancellationToken cancellationToken = default)
		{
			SessionDefinitions definitions = await LoadDefinitionsAsync(cancellationToken);
			PcEquipmentState equipment = CreateStartingEquipment(definitions.Equipment);
			SoftwareState software = new SoftwareState(definitions.Software);
			CourseState courses = new CourseState(definitions.Courses);
			GameState state = GameState.StartNew(definitions.Starting, definitions.Needs, definitions.Calendar, seed, equipment, software, courses);

			return new GameSessionState(state, seed, definitions.ContentVersion);
		}

		public async Task<GameSessionState> RestoreAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
		{
			if (data == null)
			{
				throw new ArgumentNullException(nameof(data));
			}

			SessionDefinitions definitions = await LoadDefinitionsAsync(cancellationToken);
			PcEquipmentState equipment = CreateStartingEquipment(definitions.Equipment);
			SoftwareState software = new SoftwareState(definitions.Software);
			CourseState courses = new CourseState(definitions.Courses);
			GameState state = GameState.StartNew(definitions.Starting, definitions.Needs, definitions.Calendar, data.GameSeed, equipment, software, courses);
			PcEquipmentSnapshot equipmentSnapshot = data.Equipment ?? RestoreLegacyEquipment(data.PcRating, definitions);
			SoftwareSnapshot softwareSnapshot = data.Software ?? new SoftwareSnapshot(new ContentId[0]);
			CourseSnapshot courseSnapshot = data.Courses ?? new CourseSnapshot(new ContentId[0]);
			state.Restore(new GameStateSnapshot(
				data.Character,
				data.TotalMinutes,
				data.RandomState,
				data.PcRating,
				data.Career,
				equipmentSnapshot,
				softwareSnapshot,
				courseSnapshot,
				data.Bank,
				data.FinancialJournal,
				data.Housing,
				data.Transport,
				data.Businesses,
				data.Corporation,
				data.ProcessedOperationIds,
				data.WorldChoiceOperationIds));
			state.AdRewards.Restore(data.AdRewards);
			state.BusinessIncome.Restore(data.BusinessIncome);
			state.Goods.Restore(data.Goods, _catalogProvider.Catalog.Goods);

			if (equipmentSnapshot != null && state.PcRating != data.PcRating)
			{
				throw new InvalidOperationException("The saved PC rating does not match the saved equipment loadout");
			}

			return new GameSessionState(state, data.GameSeed, data.ContentVersion);
		}

		private async Task<SessionDefinitions> LoadDefinitionsAsync(CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			await _catalogProvider.LoadAsync();
			cancellationToken.ThrowIfCancellationRequested();
			string balanceText = await _source.ReadTextAsync(StartingConfigLoader.BalancePath);
			cancellationToken.ThrowIfCancellationRequested();
			string contentVersionText = await _source.ReadTextAsync(ContentVersionLoader.Path);
			cancellationToken.ThrowIfCancellationRequested();

			StartingConfig starting = StartingConfigLoader.Load(path => balanceText);
			NeedsConfig needs = NeedsConfigLoader.Load(path => balanceText);
			GameCalendar calendar = GameCalendarLoader.Load(path => balanceText);
			int contentVersion = ContentVersionLoader.Load(contentVersionText);

			return new SessionDefinitions(
				starting,
				needs,
				calendar,
				contentVersion,
				_catalogProvider.Catalog.Equipment,
				_catalogProvider.Catalog.Presets,
				_catalogProvider.Catalog.Software,
				_catalogProvider.Catalog.Courses);
		}

		private static PcEquipmentSnapshot RestoreLegacyEquipment(int savedPcRating, SessionDefinitions definitions)
		{
			PcEquipmentState startingEquipment = CreateStartingEquipment(definitions.Equipment);

			if (savedPcRating == startingEquipment.Rating)
			{
				return null;
			}

			PcPresetDefinition matchingPreset = null;

			foreach (PcPresetDefinition preset in definitions.Presets.All)
			{
				if (preset.ExpectedRating == savedPcRating)
				{
					matchingPreset = preset;
					break;
				}
			}

			if (matchingPreset == null)
			{
				throw new InvalidOperationException("The legacy PC rating has no matching equipment preset");
			}

			return new PcEquipmentSnapshot(matchingPreset.EquipmentIds, matchingPreset.EquipmentIds);
		}

		private static PcEquipmentState CreateStartingEquipment(ContentCatalog<PcEquipmentDefinition> catalog)
		{
			PcEquipmentState equipment = new PcEquipmentState(catalog.All);

			foreach (PcEquipmentDefinition item in catalog.All)
			{
				if (item.Tier == 1)
				{
					equipment.TryAddOwnedItem(item);
					equipment.Equip(item.Slot, item.Id);
				}
			}

			if (equipment.EquippedItemCount != Enum.GetValues(typeof(PcEquipmentSlot)).Length)
			{
				throw new InvalidOperationException("The equipment catalog must provide a starting item for every PC slot");
			}

			return equipment;
		}

		private readonly struct SessionDefinitions
		{
			public SessionDefinitions(
				StartingConfig starting,
				NeedsConfig needs,
				GameCalendar calendar,
				int contentVersion,
				ContentCatalog<PcEquipmentDefinition> equipment,
				ContentCatalog<PcPresetDefinition> presets,
				ContentCatalog<SoftwareDefinition> software,
				ContentCatalog<CourseDefinition> courses)
			{
				Starting = starting;
				Needs = needs;
				Calendar = calendar;
				ContentVersion = contentVersion;
				Equipment = equipment;
				Presets = presets;
				Software = software;
				Courses = courses;
			}

			public StartingConfig Starting { get; }

			public NeedsConfig Needs { get; }

			public GameCalendar Calendar { get; }

			public int ContentVersion { get; }

			public ContentCatalog<PcEquipmentDefinition> Equipment { get; }

			public ContentCatalog<PcPresetDefinition> Presets { get; }

			public ContentCatalog<SoftwareDefinition> Software { get; }

			public ContentCatalog<CourseDefinition> Courses { get; }
		}
	}
}