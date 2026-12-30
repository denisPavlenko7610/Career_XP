using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Guid = System.Guid;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using RD.Notifications;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	internal static class SessionShellTestSupport
	{
		internal const string MainScene = "Main";

		internal sealed class FakeSessionSavePort : IGameSessionSavePort
		{
			public int SaveCalls { get; private set; }
			public TaskCompletionSource<SaveResult<GameSessionSaveData>> PendingSave { get; set; }
			public GameSessionSaveData LastData { get; private set; }

			public Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Failure(SaveStatus.NotFound));
			}

			public Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default)
			{
				SaveCalls++;
				LastData = data;

				if (PendingSave != null)
				{
					return PendingSave.Task;
				}

				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(data));
			}

			public Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default)
			{
				return Task.FromResult(SaveResult<GameSessionSaveData>.Success(null));
			}
		}

		internal sealed class FixedActionHandlerProvider : IGameSessionCommandHandlerProvider<ActionCommandHandler>
		{
			private readonly ActionCommandHandler _handler;

			public FixedActionHandlerProvider(ActionCommandHandler handler)
			{
				_handler = handler;
			}

			public bool TryGetHandler(out ActionCommandHandler handler)
			{
				handler = _handler;

				return handler != null;
			}
		}

		internal static ContentCatalog<ActionDefinition> CreateProfileActionCatalog()
		{
			ContentId actionId = ContentId.Create("test.action.profile");
			ActionDefinition action = new ActionDefinition(
				actionId,
				"test.action.profile.name",
				60,
				0,
				new ActionRequirement(actionId, 0, 0, null),
				new ActionEffect(actionId, 25, -10, 0, 500),
				0,
				"test.handler");

			return new ContentCatalog<ActionDefinition>(new ActionDefinition[] { action });
		}

		internal static GameState CreateProfileState(
			int satiety,
			int energy,
			long moneyMinor = 15000,
			int pcRating = StartingConfig.DefaultPcRating
		)
		{
			return GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480, pcRating),
				new NeedsConfig(3),
				new GameCalendar(30),
				17);
		}

		internal static PcEquipmentState CreateEquipment(ClassicCatalog catalog, int tier)
		{
			ContentId presetId = ContentId.Create("classic.preset." + tier.ToString(CultureInfo.InvariantCulture));
			PcPresetDefinition preset = catalog.Presets.Get(presetId);
			PcEquipmentState equipment = new PcEquipmentState(catalog.Equipment.All);

			foreach (ContentId itemId in preset.EquipmentIds)
			{
				Assert.IsTrue(equipment.TryAddOwnedItem(catalog.Equipment.Get(itemId)));
			}

			Assert.AreEqual(PcEquipmentPresetResult.Applied, equipment.ApplyPreset(preset));

			return equipment;
		}

		internal static PcEquipmentDefinition GetEquipmentItem(ClassicCatalog catalog, PcEquipmentSlot slot, int tier)
		{
			foreach (PcEquipmentDefinition item in catalog.Equipment.All)
			{
				if (item.Slot == slot && item.Tier == tier)
				{
					return item;
				}
			}

			Assert.Fail("The equipment catalog is missing the requested slot tier");

			return null;
		}

		internal static int GetActionDuration(GameState state, ClassicCatalog catalog, string actionId)
		{
			ContentId targetId = ContentId.Create(actionId);
			ActionQueryService query = new ActionQueryService(state, catalog.Actions, catalog.Rest, catalog.Housing, catalog.Transports);

			foreach (ActionQueryResult action in query.GetActions())
			{
				if (action.ActionId == targetId)
				{
					return action.DurationMinutes;
				}
			}

			Assert.Fail("The action projection must contain " + actionId);

			return 0;
		}

		internal static int GetGigDuration(GameState state, ClassicCatalog catalog, string gigId)
		{
			ContentId targetId = ContentId.Create(gigId);
			CareerWorkProjection projection = new CareerWorkProjectionQueryService(
				state,
				catalog.Ranks,
				catalog.Gigs,
				catalog.Transports).GetProjection();

			foreach (CareerGigProjection gig in projection.Gigs)
			{
				if (gig.Id == targetId)
				{
					return gig.DurationMinutes;
				}
			}

			Assert.Fail("The gig projection must contain " + gigId);

			return 0;
		}

		internal static IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
			yield return null;
			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			float deadline = Time.realtimeSinceStartup + 20f;

			while (!catalogProvider.IsLoaded && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing the shell");
			scope.Container.Resolve<ActivityRunner>().Speed = 100000d;
		}

		internal static SessionShellScreen FindShell()
		{
			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();

			Assert.AreEqual(1, screens.Length, "Main scene must hold exactly one session shell");

			return screens[0];
		}

		internal static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		internal static void PressKey(VisualElement target, char character, KeyCode keyCode, EventModifiers modifiers = EventModifiers.None)
		{
			using (KeyDownEvent keyDown = KeyDownEvent.GetPooled(character, keyCode, modifiers))
			{
				keyDown.target = target;
				target.SendEvent(keyDown);
			}
		}

		internal static void PressNavigationCancel(VisualElement target)
		{
			using (NavigationCancelEvent navigationCancel = NavigationCancelEvent.GetPooled())
			{
				navigationCancel.target = target;
				target.SendEvent(navigationCancel);
			}
		}

		internal static void Tap(Button button)
		{
			Vector2 position = button.worldBound.center;
			Event mouseDown = new Event
			{
				type = EventType.MouseDown,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerDownEvent pointerDown = PointerDownEvent.GetPooled(mouseDown))
			{
				pointerDown.target = button;
				button.SendEvent(pointerDown);
			}

			Event mouseUp = new Event
			{
				type = EventType.MouseUp,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerUpEvent pointerUp = PointerUpEvent.GetPooled(mouseUp))
			{
				pointerUp.target = button;
				button.SendEvent(pointerUp);
			}
		}

		internal static IEnumerator SetLayoutWidth(VisualElement layoutRoot, float width)
		{
			layoutRoot.style.width = width;
			yield return null;
			yield return null;
		}
	}
}
