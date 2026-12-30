using System.Collections;
using System.IO;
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

		private string _previousSaveDirectory;
		private string _saveDirectory;

		[SetUp]
		public void UseIsolatedSaveDirectory()
		{
			string variable = ApplicationInstaller.SaveDirectoryVariable;
			_previousSaveDirectory = System.Environment.GetEnvironmentVariable(variable);
			_saveDirectory = Path.Combine(Path.GetTempPath(), "CareerXP.SessionMenu." + System.Guid.NewGuid().ToString("N"));
			System.Environment.SetEnvironmentVariable(variable, _saveDirectory);
		}

		[TearDown]
		public void RestoreSaveDirectory()
		{
			System.Environment.SetEnvironmentVariable(ApplicationInstaller.SaveDirectoryVariable, _previousSaveDirectory);
			if (Directory.Exists(_saveDirectory))
			{
				Directory.Delete(_saveDirectory, true);
			}
		}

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
				Assert.IsTrue(menu.AnimationsEnabled, "Animations are on by default");
				menu.SetAnimationsEnabled(false);
				Assert.IsFalse(menu.Root.Q<RoomSceneView>().IsMotionEnabled);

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
				Assert.IsFalse(restored.Get(UserPreferenceKeys.AnimationsEnabled));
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
		public IEnumerator SaveRecovery_RequiresConfirmationAndOffersRetryAndMenu()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			VisualElement host = CreateRoot();
			Object.FindObjectsByType<SessionShellScreen>()[0].GetComponent<UIDocument>().rootVisualElement.Add(host);
			SettingsService settings = new SettingsService(new MemoryKeyValueStore());
			string previousLocale = localization.CurrentLocale;
			float previousVolume = AudioListener.volume;
			SessionMenuView menu = new SessionMenuView(host, localization, settings);
			int retryRequests = 0;
			int restoreRequests = 0;
			menu.RecoveryRetryRequested += () => retryRequests++;
			menu.BackupRecoveryConfirmed += () => restoreRequests++;

			try
			{
				menu.SetRecoveryStatus(SaveStatus.Succeeded, SaveStatus.NotFound);
				Assert.IsTrue(host.Q<Button>(SessionMenuView.ContinueButtonName).enabledSelf);
				Assert.AreEqual(string.Empty, host.Q<Label>(SessionMenuView.MainStatusName).text);

				menu.SetRecoveryStatus(SaveStatus.InvalidData, SaveStatus.Succeeded);
				Button retryButton = host.Q<Button>(SessionMenuView.RecoveryRetryButtonName);
				Button restoreButton = host.Q<Button>(SessionMenuView.RecoveryRestoreButtonName);
				Button menuButton = host.Q<Button>(SessionMenuView.RecoveryMenuButtonName);
				Label backupStatus = host.Q<Label>(SessionMenuView.RecoveryBackupStatusName);

				Assert.IsTrue(menu.IsRecoveryVisible);
				Assert.IsFalse(host.Q<Button>(SessionMenuView.ContinueButtonName).enabledSelf);
				Assert.AreEqual(localization.Get("menu.recovery.backup-available"), backupStatus.text);
				Assert.IsTrue(restoreButton.enabledSelf);

				Submit(retryButton);
				Assert.AreEqual(1, retryRequests);

				Submit(restoreButton);
				Assert.AreEqual(DisplayStyle.Flex, host.Q<VisualElement>("session-menu-recovery-confirmation").resolvedStyle.display);
				Submit(host.Q<Button>(SessionMenuView.CancelRecoveryButtonName));
				Assert.AreEqual(0, restoreRequests, "Cancelling recovery must not submit a restore");

				Submit(restoreButton);
				Submit(host.Q<Button>(SessionMenuView.ConfirmRecoveryButtonName));
				Assert.AreEqual(1, restoreRequests, "Only explicit confirmation must submit a restore");

				string[] locales = new string[] { "en", "uk", "ru" };
				string[] expectedRetryLabels = new string[] { "Retry loading", "Повторити завантаження", "Повторить загрузку" };

				for (int index = 0; index < locales.Length; index++)
				{
					yield return localization.SetLocaleAsync(locales[index]);
					yield return null;

					Assert.AreEqual(expectedRetryLabels[index], retryButton.text);
				}

				menu.SetRecoveryStatus(SaveStatus.InvalidData, SaveStatus.InvalidData);
				yield return null;
				Assert.IsFalse(restoreButton.enabledSelf, "An invalid backup cannot be restored");
				Assert.AreEqual(localization.Get("menu.recovery.backup-invalid"), backupStatus.text);
				Submit(menuButton);
				yield return null;
				Assert.IsFalse(menu.IsRecoveryVisible);
				Assert.AreEqual(DisplayStyle.Flex, host.Q<VisualElement>("session-menu-main").resolvedStyle.display);
			}
			finally
			{
				menu.Dispose();
				host.RemoveFromHierarchy();
				AudioListener.volume = previousVolume;
				_ = localization.SetLocaleAsync(previousLocale);
			}
		}

		[UnityTest]
		public IEnumerator Settings_ChangingLanguagePreservesActiveGameSession()
		{
			yield return OpenMain();

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();
			Assert.AreEqual(1, scopes.Length, "Main scene must hold exactly one session scope");
			Assert.AreEqual(1, screens.Length, "Main scene must hold exactly one session shell");
			GameSession session = scopes[0].Container.Resolve<GameSession>();
			ISettingsService settings = scopes[0].Container.Resolve<ISettingsService>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			SessionShellScreen screen = screens[0];
			VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
			string previousLocale = settings.Get(UserPreferenceKeys.Locale);

			try
			{
				screen.Menu.SelectLocale("en");

				for (int frame = 0; frame < 120 && localization.CurrentLocale != "en"; frame++)
				{
					yield return null;
				}

				Submit(root.Q<Button>(SessionMenuView.NewGameButtonName));
				Submit(root.Q<Button>("session-menu-new-game-confirm"));

				for (int frame = 0; frame < 300 && !session.HasState; frame++)
				{
					yield return null;
				}

				Assert.IsTrue(session.HasState, "New Game must create a session before changing language");
				GameState originalState = session.State;
				System.Guid sessionId = session.SessionId;
				long revision = session.Revision;
				long gameMinute = session.State.Clock.TotalMinutes;
				screen.Menu.ShowSettings();

				DropdownField languageField = root.Q<DropdownField>(SessionMenuView.LanguageFieldName);
				Assert.IsNotNull(languageField);
				languageField.value = localization.Get("settings.language.ukrainian");

				for (int frame = 0; frame < 120 && localization.CurrentLocale != "uk"; frame++)
				{
					yield return null;
				}

				Assert.AreEqual("uk", localization.CurrentLocale);
				Assert.AreEqual("uk", settings.Get(UserPreferenceKeys.Locale));
				Assert.AreSame(originalState, session.State, "Changing language must not replace the game state");
				Assert.AreEqual(sessionId, session.SessionId, "Changing language must not create a new game session");
				Assert.AreEqual(revision, session.Revision, "Changing language must not mutate the game state");
				Assert.AreEqual(gameMinute, session.State.Clock.TotalMinutes, "Changing language must not advance game time");
			}
			finally
			{
				screen.Menu.SelectLocale(previousLocale);
			}
		}

		[UnityTest]
		public IEnumerator MainMenu_NoSaveDisablesContinueAndExcludesEraSelection()
		{
			yield return OpenMain();

			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();
			Assert.AreEqual(1, screens.Length, "Main scene must hold exactly one session shell");
			VisualElement root = screens[0].GetComponent<UIDocument>().rootVisualElement;
			VisualElement mainPanel = root.Q<VisualElement>("session-menu-main");
			screens[0].Menu.SetContinueStatus(SaveStatus.NotFound);

			Assert.IsFalse(root.Q<Button>(SessionMenuView.ContinueButtonName).enabledSelf);
			Assert.IsNotNull(root.Q<Button>(SessionMenuView.NewGameButtonName));
			Assert.IsNotNull(root.Q<Button>(SessionMenuView.SettingsButtonName));

			int buttonCount = 0;
			mainPanel.Query<Button>().ForEach(button => buttonCount++);
			Assert.AreEqual(3, buttonCount, "Classic must not show an era selector or unsupported exit action in the Editor");

			int dropdownCount = 0;
			mainPanel.Query<DropdownField>().ForEach(dropdown => dropdownCount++);
			Assert.AreEqual(0, dropdownCount, "Classic must not expose an era-selection dropdown");
		}

		[UnityTest]
		public IEnumerator ExitButton_RequestsExitOnlyOnSupportedWindowsPlatforms()
		{
			Assert.IsTrue(SessionMenuView.SupportsExitAction(RuntimePlatform.WindowsPlayer));
			Assert.IsTrue(SessionMenuView.SupportsExitAction(RuntimePlatform.WSAPlayerX86));
			Assert.IsTrue(SessionMenuView.SupportsExitAction(RuntimePlatform.WSAPlayerX64));
			Assert.IsTrue(SessionMenuView.SupportsExitAction(RuntimePlatform.WSAPlayerARM));
			Assert.IsFalse(SessionMenuView.SupportsExitAction(RuntimePlatform.WebGLPlayer));
			Assert.IsFalse(SessionMenuView.SupportsExitAction(RuntimePlatform.Android));
			Assert.IsFalse(SessionMenuView.SupportsExitAction(RuntimePlatform.WindowsEditor));

			yield return OpenMain();

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			SessionShellScreen[] screens = Object.FindObjectsByType<SessionShellScreen>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			VisualElement sceneRoot = screens[0].GetComponent<UIDocument>().rootVisualElement;
			VisualElement host = CreateRoot();
			sceneRoot.Add(host);
			SettingsService settings = new SettingsService(new MemoryKeyValueStore());
			string previousLocale = localization.CurrentLocale;
			float previousVolume = AudioListener.volume;
			SessionMenuView menu = new SessionMenuView(host, localization, settings, true);
			int exitRequests = 0;
			menu.ExitRequested += () => exitRequests++;

			try
			{
				Button exitButton = host.Q<Button>(SessionMenuView.ExitButtonName);
				Assert.IsNotNull(exitButton);
				string[] locales = new string[] { "en", "uk", "ru" };
				string[] expectedExitLabels = new string[] { "Exit", "Вийти", "Выйти" };

				for (int index = 0; index < locales.Length; index++)
				{
					yield return localization.SetLocaleAsync(locales[index]);
					yield return null;

					Assert.AreEqual(expectedExitLabels[index], exitButton.text);
				}

				Submit(exitButton);

				Assert.AreEqual(1, exitRequests, "The exit action must dispatch exactly once");
			}
			finally
			{
				menu.Dispose();
				host.RemoveFromHierarchy();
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
			Submit(root.Q<Button>("session-menu-new-game-cancel"));

			Assert.AreEqual(0, newGameRequests);
			Assert.IsFalse(session.HasState);

			Submit(newGameButton);
			Submit(root.Q<Button>("session-menu-new-game-confirm"));

			for (int frame = 0; frame < 300 && !session.HasState; frame++)
			{
				yield return null;
			}

			string status = root.Q<Label>(SessionMenuView.MainStatusName).text;
			Assert.IsTrue(
				session.HasState,
				$"New Game must create a session through the lifecycle service; requests={newGameRequests}, enabled={newGameButton.enabledSelf}, status={status}");
			Assert.IsFalse(screens[0].Menu.IsVisible, "A successful new game must close the menu");

			long savedSeed = session.GameSeed;
			yield return OpenMain();

			scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			screens = Object.FindObjectsByType<SessionShellScreen>();
			session = scopes[0].Container.Resolve<GameSession>();
			root = screens[0].GetComponent<UIDocument>().rootVisualElement;
			Button continueButton = root.Q<Button>(SessionMenuView.ContinueButtonName);
			for (int frame = 0; frame < 300 && !continueButton.enabledSelf; frame++)
			{
				yield return null;
			}

			Assert.IsTrue(continueButton.enabledSelf, "The initial save must be available immediately");
			Submit(root.Q<Button>(SessionMenuView.NewGameButtonName));
			Submit(root.Q<Button>("session-menu-new-game-cancel"));
			Submit(continueButton);

			for (int frame = 0; frame < 300 && !session.HasState; frame++)
			{
				yield return null;
			}

			Assert.IsTrue(session.HasState);
			Assert.AreEqual(savedSeed, session.GameSeed);
		}
	}
}