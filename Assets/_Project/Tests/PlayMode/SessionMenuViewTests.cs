using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Foundation;
using RD.Localization;
using RD.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class SessionMenuViewTests
	{
		private const string MainScene = "Main";

		private static IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			Assert.AreEqual(1, scopes.Length, "Main scene must hold exactly one session scope");
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
		}

		private static VisualElement CreateRoot()
		{
			VisualElement root = new VisualElement();
			VisualElement header = new VisualElement();
			header.AddToClassList("shell-header");
			root.Add(header);

			return root;
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		[UnityTest]
		public IEnumerator Settings_ResetConfirmation_PersistsPreferencesAndClampsVolume()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			MemoryKeyValueStore store = new MemoryKeyValueStore();
			SettingsService settings = new SettingsService(store);
			VisualElement root = CreateRoot();
			string previousLocale = localization.CurrentLocale;
			float previousVolume = AudioListener.volume;
			SessionMenuView menu = new SessionMenuView(root, localization, settings);
			int resetRequests = 0;
			menu.ResetConfirmed += () => resetRequests++;

			try
			{
				menu.SetContinueStatus(SaveStatus.NotFound);
				Assert.IsFalse(root.Q<Button>(SessionMenuView.ContinueButtonName).enabledSelf);
				Assert.AreEqual(localization.Get("menu.error.no-save"), root.Q<Label>(SessionMenuView.MainStatusName).text);

				menu.SelectLocale("uk");
				menu.SetAudioVolume(float.NaN);
				Assert.AreEqual(0f, settings.Get(UserPreferenceKeys.AudioVolume));
				menu.SetAudioVolume(1.5f);
				Assert.AreEqual(1f, settings.Get(UserPreferenceKeys.AudioVolume));
				menu.SetVibrationEnabled(false);
				Assert.IsFalse(settings.Get(UserPreferenceKeys.VibrationEnabled));

				menu.ShowResetConfirmation();
				menu.CancelReset();
				Assert.AreEqual(0, resetRequests, "Cancelling reset must not request deletion");
				menu.ShowResetConfirmation();
				menu.ConfirmReset();
				Assert.AreEqual(1, resetRequests, "Only explicit confirmation must request deletion");

				SettingsService restored = new SettingsService(store);
				Assert.AreEqual("uk", restored.Get(UserPreferenceKeys.Locale));
				Assert.AreEqual(1f, restored.Get(UserPreferenceKeys.AudioVolume));
				Assert.IsFalse(restored.Get(UserPreferenceKeys.VibrationEnabled));
			}
			finally
			{
				menu.Dispose();
				root.RemoveFromHierarchy();
				AudioListener.volume = previousVolume;
				_ = localization.SetLocaleAsync(previousLocale);
			}
		}

		[UnityTest]
		public IEnumerator NewGameButton_StartsSessionAndClosesMenu()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();
			Assert.AreEqual(1, screens.Length, "Main scene must hold exactly one session shell");
			GameSession session = scopes[0].Container.Resolve<GameSession>();
			Assert.IsFalse(session.HasState);
			VisualElement root = screens[0].GetComponent<UIDocument>().rootVisualElement;
			Button newGameButton = root.Q<Button>(SessionMenuView.NewGameButtonName);
			int newGameRequests = 0;
			screens[0].Menu.NewGameRequested += () => newGameRequests++;

			Submit(newGameButton);

			for (int frame = 0; frame < 300 && !session.HasState; frame++)
			{
				yield return null;
			}

			string status = root.Q<Label>(SessionMenuView.MainStatusName).text;
			Assert.IsTrue(
				session.HasState,
				$"New Game must create a session through the lifecycle service; requests={newGameRequests}, enabled={newGameButton.enabledSelf}, status={status}");
			Assert.IsFalse(screens[0].Menu.IsVisible, "A successful new game must close the menu");
		}
	}
}