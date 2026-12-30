using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using RD.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SessionMenuView : IDisposable
	{
		public const string MenuButtonName = "shell-menu";
		public const string OverlayName = "session-menu-overlay";
		public const string ContinueButtonName = "session-menu-continue";
		public const string NewGameButtonName = "session-menu-new-game";
		public const string SettingsButtonName = "session-menu-settings";
		public const string ExitButtonName = "session-menu-exit";
		public const string LanguageFieldName = "session-menu-language";
		public const string VolumeSliderName = "session-menu-volume";
		public const string VibrationToggleName = "session-menu-vibration";
		public const string AnimationsToggleName = "session-menu-animations";
		public const string ResetButtonName = "session-menu-reset";
		public const string ConfirmResetButtonName = "session-menu-reset-confirm";
		public const string CancelResetButtonName = "session-menu-reset-cancel";
		public const string MainStatusName = "session-menu-main-status";
		public const string SettingsStatusName = "session-menu-settings-status";
		public const string RecoveryPanelName = "session-menu-recovery-panel";
		public const string RecoveryStatusName = "session-menu-recovery-status";
		public const string RecoveryBackupStatusName = "session-menu-recovery-backup-status";
		public const string RecoveryRetryButtonName = "session-menu-recovery-retry";
		public const string RecoveryRestoreButtonName = "session-menu-recovery-restore";
		public const string RecoveryMenuButtonName = "session-menu-recovery-menu";
		public const string ConfirmRecoveryButtonName = "session-menu-recovery-confirm";
		public const string CancelRecoveryButtonName = "session-menu-recovery-cancel";
		public const string CreditsLabelName = "session-menu-credits";
		public const string CareerPathName = "session-menu-career";
		public const string TaglineName = "session-menu-tagline";
		public const string PrivacyOptionsButtonName = "session-menu-ad-privacy";

		private const int SceneHour = 18;
		private const float SceneMargin = 12f;
		private const float MainPanelBottomPadding = 84f;
		private const float CareerBottomPadding = 12f;

		private readonly ILocalizationService _localization;
		private readonly ISettingsService _settings;
		private readonly Button _menuButton;
		private readonly Button _continueButton;
		private readonly Button _newGameButton;
		private readonly Button _settingsButton;
		private readonly Button _exitButton;
		private readonly Button _backButton;
		private readonly Button _resetButton;
		private readonly Button _privacyButton;
		private readonly ConfirmationDialogView _newGameDialog;
		private readonly ConfirmationDialogView _resetDialog;
		private readonly ConfirmationDialogView _backupRecoveryDialog;
		private readonly Button _recoveryRetryButton;
		private readonly Button _recoveryRestoreButton;
		private readonly Button _recoveryMenuButton;
		private readonly DropdownField _languageField;
		private readonly Slider _volumeSlider;
		private readonly Label _volumeLabel;
		private readonly Toggle _vibrationToggle;
		private readonly Label _vibrationLabel;
		private readonly Toggle _animationsToggle;
		private readonly Label _animationsLabel;
		private readonly RoomSceneView _scene;
		private readonly Label _creditsLabel;
		private readonly Label _mainTitle;
		private readonly Label _settingsTitle;
		private readonly Label _mainStatus;
		private readonly Label _settingsStatus;
		private readonly Label _recoveryTitle;
		private readonly Label _recoveryStatus;
		private readonly Label _recoveryBackupStatus;
		private readonly VisualElement _mainPanel;
		private readonly VisualElement _settingsPanel;
		private readonly VisualElement _recoveryPanel;
		private readonly VisualElement _careerPath;
		private readonly Label _tagline;
		private readonly List<string> _rankNameKeys = new List<string>();
		private int _currentRankIndex = -1;
		private bool _continueAvailable;
		private bool _backupAvailable;
		private bool _busy;
		private bool _isSettingsVisible;
		private bool _isRecoveryVisible;
		private bool _isResetConfirmationVisible;
		private bool _disposed;
		private float _safeTop;
		private string _mainStatusKey;
		private string _settingsStatusKey;
		private string _recoveryStatusKey;
		private string _recoveryBackupStatusKey;

		public SessionMenuView(VisualElement root, ILocalizationService localization, ISettingsService settings)
			: this(root, localization, settings, SupportsExitAction(Application.platform))
		{
		}

		public SessionMenuView(VisualElement root, ILocalizationService localization, ISettingsService settings, bool exitActionAvailable)
		{
			if (root == null)
			{
				throw new ArgumentNullException(nameof(root));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			VisualElement header = root.Q<VisualElement>(className: "shell-header");

			if (header == null)
			{
				throw new InvalidOperationException("Session menu requires the shell header");
			}

			_menuButton = CreateButton(MenuButtonName, "button-secondary");
			_menuButton.AddToClassList("session-menu-button");
			_menuButton.clicked += OnMenuButtonClicked;
			header.Add(_menuButton);

			Root = new VisualElement();
			Root.name = OverlayName;
			Root.AddToClassList("session-menu-overlay");

			_mainPanel = CreatePanel("session-menu-main");
			_mainTitle = CreateLabel("session-menu-main-title", "text-title");
			_continueButton = CreateButton(ContinueButtonName, "button-primary");
			_newGameButton = CreateButton(NewGameButtonName, "button-secondary");
			_settingsButton = CreateButton(SettingsButtonName, "button-secondary");
			_exitButton = exitActionAvailable ? CreateButton(ExitButtonName, "button-secondary") : null;
			_mainStatus = CreateLabel(MainStatusName, "text-warning");
			_mainStatus.AddToClassList("session-menu-status");
			_mainStatus.AddToClassList(SharedUiComponents.EmptyStatusClass);
			_tagline = CreateLabel(TaglineName, "text-body");
			_mainPanel.Add(_mainTitle);
			_mainPanel.Add(_tagline);
			_mainPanel.Add(_continueButton);
			_mainPanel.Add(_newGameButton);
			_mainPanel.Add(_settingsButton);
			if (_exitButton != null)
			{
				_mainPanel.Add(_exitButton);
			}

			_mainPanel.Add(_mainStatus);

			_recoveryPanel = CreatePanel(RecoveryPanelName);
			_recoveryTitle = CreateLabel("session-menu-recovery-title", "text-title");
			_recoveryStatus = CreateLabel(RecoveryStatusName, "text-warning");
			_recoveryStatus.AddToClassList("session-menu-status");
			_recoveryStatus.AddToClassList(SharedUiComponents.EmptyStatusClass);
			_recoveryBackupStatus = CreateLabel(RecoveryBackupStatusName, "text-body");
			_recoveryRetryButton = CreateButton(RecoveryRetryButtonName, "button-primary");
			_recoveryRetryButton.clicked += OnRecoveryRetryClicked;
			_recoveryRestoreButton = CreateButton(RecoveryRestoreButtonName, "button-secondary");
			_recoveryRestoreButton.clicked += OnRecoveryRestoreClicked;
			_recoveryMenuButton = CreateButton(RecoveryMenuButtonName, "button-secondary");
			_recoveryMenuButton.clicked += OnRecoveryMenuClicked;
			_recoveryPanel.Add(_recoveryTitle);
			_recoveryPanel.Add(_recoveryStatus);
			_recoveryPanel.Add(_recoveryBackupStatus);
			_recoveryPanel.Add(_recoveryRetryButton);
			_recoveryPanel.Add(_recoveryRestoreButton);
			_recoveryPanel.Add(_recoveryMenuButton);
			_recoveryPanel.style.display = DisplayStyle.None;

			_settingsPanel = CreatePanel("session-menu-settings-panel");
			_settingsTitle = CreateLabel("session-menu-settings-title", "text-title");
			_languageField = new DropdownField();
			_languageField.name = LanguageFieldName;
			_languageField.AddToClassList("session-menu-control");
			_languageField.RegisterValueChangedCallback(OnLanguageChanged);
			_volumeLabel = CreateLabel("session-menu-volume-label", "text-body");
			_volumeSlider = new Slider(0f, 100f);
			_volumeSlider.name = VolumeSliderName;
			_volumeSlider.AddToClassList("session-menu-control");
			_volumeSlider.RegisterValueChangedCallback(OnVolumeChanged);
			VisualElement vibrationRow = new VisualElement();
			vibrationRow.AddToClassList("layout-row");
			vibrationRow.AddToClassList("session-menu-vibration-row");
			_vibrationLabel = CreateLabel("session-menu-vibration-label", "text-body");
			_vibrationToggle = new Toggle();
			_vibrationToggle.name = VibrationToggleName;
			_vibrationToggle.AddToClassList("session-menu-control");
			_vibrationToggle.RegisterValueChangedCallback(OnVibrationChanged);
			vibrationRow.Add(_vibrationLabel);
			vibrationRow.Add(_vibrationToggle);
			VisualElement animationsRow = new VisualElement();
			animationsRow.AddToClassList("layout-row");
			animationsRow.AddToClassList("session-menu-vibration-row");
			_animationsLabel = CreateLabel("session-menu-animations-label", "text-body");
			_animationsToggle = new Toggle();
			_animationsToggle.name = AnimationsToggleName;
			_animationsToggle.AddToClassList("session-menu-control");
			_animationsToggle.RegisterValueChangedCallback(OnAnimationsChanged);
			animationsRow.Add(_animationsLabel);
			animationsRow.Add(_animationsToggle);
			_backButton = CreateButton("session-menu-back", "button-secondary");
			_resetButton = CreateButton(ResetButtonName, "button-destructive");
			_privacyButton = CreateButton(PrivacyOptionsButtonName, "button-secondary");
			_privacyButton.style.display = DisplayStyle.None;
			_privacyButton.clicked += OnPrivacyClicked;
			_settingsStatus = CreateLabel(SettingsStatusName, "text-warning");
			_settingsStatus.AddToClassList("session-menu-status");
			_settingsStatus.AddToClassList(SharedUiComponents.EmptyStatusClass);
			_settingsPanel.Add(_settingsTitle);
			_settingsPanel.Add(_languageField);
			_settingsPanel.Add(_volumeLabel);
			_settingsPanel.Add(_volumeSlider);
			_settingsPanel.Add(vibrationRow);
			_settingsPanel.Add(animationsRow);
			_creditsLabel = CreateLabel(CreditsLabelName, "text-caption");
			_creditsLabel.AddToClassList("session-menu-credits");
			_settingsPanel.Add(_settingsStatus);
			_settingsPanel.Add(_privacyButton);
			_settingsPanel.Add(_resetButton);
			_settingsPanel.Add(_backButton);
			_settingsPanel.Add(_creditsLabel);

			_mainPanel.RegisterCallback<GeometryChangedEvent>(change => UpdateSceneInsets());
			_careerPath = new VisualElement();
			_careerPath.name = CareerPathName;
			_careerPath.AddToClassList("session-menu-career");
			_careerPath.pickingMode = PickingMode.Ignore;
			_careerPath.style.display = DisplayStyle.None;
			_scene = new RoomSceneView();
			_scene.SetHour(SceneHour);
			_scene.SetMotionEnabled(AnimationsEnabled);
			Root.Add(_scene);
			Root.Add(_mainPanel);
			Root.Add(_careerPath);
			Root.Add(_settingsPanel);
			Root.Add(_recoveryPanel);
			_newGameDialog = new ConfirmationDialogView(
				Root,
				_localization,
				"session-menu-new-game-panel",
				"session-menu-new-game-title",
				"session-menu-new-game-message",
				"session-menu-new-game-confirm",
				"session-menu-new-game-cancel",
				true,
				"menu.new-game",
				"settings.reset.cancel");
			_resetDialog = new ConfirmationDialogView(
				Root,
				_localization,
				"session-menu-reset-panel",
				"session-menu-reset-title",
				"session-menu-reset-message",
				ConfirmResetButtonName,
				CancelResetButtonName,
				true,
				"settings.reset.confirm",
				"settings.reset.cancel");
			_backupRecoveryDialog = new ConfirmationDialogView(
				Root,
				_localization,
				"session-menu-recovery-confirmation",
				"session-menu-recovery-confirmation-title",
				"session-menu-recovery-confirmation-message",
				ConfirmRecoveryButtonName,
				CancelRecoveryButtonName,
				false,
				"menu.recovery.confirm",
				"menu.recovery.cancel");
			VisualElement shellRoot = root.Q<VisualElement>(className: "shell-root");
			(shellRoot ?? root).Add(Root);

			_continueButton.clicked += OnContinueClicked;
			_newGameButton.clicked += OnNewGameClicked;
			_settingsButton.clicked += OnSettingsClicked;
			if (_exitButton != null)
			{
				_exitButton.clicked += OnExitClicked;
			}

			_backButton.clicked += OnBackClicked;
			_resetButton.clicked += OnResetClicked;
			_localization.LocaleChanged += OnLocaleChanged;

			AudioListener.volume = _settings.Get(UserPreferenceKeys.AudioVolume);
			RefreshLocalizedText();
			ShowMenu();
		}

		public event Action ContinueRequested;
		public event Action NewGameRequested;
		public event Action ExitRequested;
		public event Action ResetConfirmed;
		public event Action RecoveryRetryRequested;
		public event Action BackupRecoveryConfirmed;
		public event Action PrivacyOptionsRequested;

		public VisualElement Root { get; }

		public static bool SupportsExitAction(RuntimePlatform platform)
		{
			return platform == RuntimePlatform.WindowsPlayer
				|| platform == RuntimePlatform.WSAPlayerX86
				|| platform == RuntimePlatform.WSAPlayerX64
				|| platform == RuntimePlatform.WSAPlayerARM;
		}

		public bool IsVisible { get; private set; }

		public bool AnimationsEnabled
		{
			get { return _settings.Get(UserPreferenceKeys.AnimationsEnabled); }
		}

		public bool IsSettingsVisible
		{
			get { return _isSettingsVisible; }
		}

		public bool IsRecoveryVisible
		{
			get { return _isRecoveryVisible; }
		}

		public void SetContinueStatus(SaveStatus status)
		{
			_continueAvailable = status == SaveStatus.Succeeded;
			_mainStatusKey = status == SaveStatus.Succeeded
				? null
				: GetSaveStatusKey(status);
			RefreshLocalizedText();
			UpdateButtonStates();
		}

		public void SetRecoveryStatus(SaveStatus primaryStatus, SaveStatus backupStatus)
		{
			SetContinueStatus(primaryStatus);
			_backupAvailable = backupStatus == SaveStatus.Succeeded;
			_recoveryStatusKey = GetSaveStatusKey(primaryStatus);
			_recoveryBackupStatusKey = GetBackupStatusKey(backupStatus);
			_isRecoveryVisible = primaryStatus == SaveStatus.InvalidData
				|| (primaryStatus == SaveStatus.NotFound && _backupAvailable);

			RefreshLocalizedText();

			if (_isRecoveryVisible)
			{
				ShowRecovery();
			}
			else if (IsVisible && !_isSettingsVisible)
			{
				ShowMenu();
			}
		}

		public void ShowCareer(IReadOnlyList<string> rankNameKeys, int currentRankIndex)
		{
			if (_disposed)
			{
				return;
			}

			_rankNameKeys.Clear();

			if (rankNameKeys != null)
			{
				_rankNameKeys.AddRange(rankNameKeys);
			}

			_currentRankIndex = currentRankIndex;
			_scene.SetStage(RoomSceneView.GetStage(currentRankIndex));
			RefreshCareerPath();
		}

		public void SetPrivacyOptionsVisible(bool visible)
		{
			_privacyButton.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public void SetBusy(bool busy)
		{
			_busy = busy;
			UpdateButtonStates();
		}

		public void ShowTransitionResult(SessionTransitionResult result)
		{
			if (result.Succeeded)
			{
				return;
			}

			string key = GetTransitionStatusKey(result.Status);

			if (_isRecoveryVisible)
			{
				_recoveryStatusKey = key;
			}
			else if (_isSettingsVisible)
			{
				_settingsStatusKey = key;
			}
			else
			{
				_mainStatusKey = key;
			}

			RefreshLocalizedText();
		}

		public void ShowMenu()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = false;
			_isRecoveryVisible = false;
			_isResetConfirmationVisible = false;
			_newGameDialog.Dismiss();
			_resetDialog.Dismiss();
			_backupRecoveryDialog.Dismiss();
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.Flex;
			_settingsPanel.style.display = DisplayStyle.None;
			_recoveryPanel.style.display = DisplayStyle.None;
			RefreshCareerPath();
		}

		public void ShowSettings()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = true;
			_isRecoveryVisible = false;
			_isResetConfirmationVisible = false;
			_newGameDialog.Dismiss();
			_resetDialog.Dismiss();
			_backupRecoveryDialog.Dismiss();
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.None;
			_settingsPanel.style.display = DisplayStyle.Flex;
			_recoveryPanel.style.display = DisplayStyle.None;
			RefreshCareerPath();
		}

		private void ShowRecovery()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = false;
			_isRecoveryVisible = true;
			_isResetConfirmationVisible = false;
			_newGameDialog.Dismiss();
			_resetDialog.Dismiss();
			_backupRecoveryDialog.Dismiss();
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.None;
			_settingsPanel.style.display = DisplayStyle.None;
			_recoveryPanel.style.display = DisplayStyle.Flex;
			UpdateButtonStates();
		}

		public void ShowResetConfirmation()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = true;
			_isRecoveryVisible = false;
			_isResetConfirmationVisible = true;
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.None;
			_settingsPanel.style.display = DisplayStyle.Flex;
			_recoveryPanel.style.display = DisplayStyle.None;
			_backupRecoveryDialog.Dismiss();
			_resetDialog.Show(
				"settings.reset.title",
				"settings.reset.confirmation",
				OnResetDialogConfirmed,
				OnResetDialogCancelled);
		}

		public void CancelReset()
		{
			_resetDialog.Cancel();
		}

		public void ConfirmReset()
		{
			_resetDialog.Confirm();
		}

		public void Hide()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = false;
			_isRecoveryVisible = false;
			_isResetConfirmationVisible = false;
			_newGameDialog.Dismiss();
			_resetDialog.Dismiss();
			_backupRecoveryDialog.Dismiss();
			Root.style.display = DisplayStyle.None;
		}

		public void SelectLocale(string locale)
		{
			ThrowIfDisposed();
			_settings.Set(UserPreferenceKeys.Locale, locale);
			_settings.Flush();
			string normalizedLocale = _settings.Get(UserPreferenceKeys.Locale);
			_ = _localization.SetLocaleAsync(normalizedLocale);
			RefreshLocalizedText();
		}

		public void SetAudioVolume(float volume)
		{
			ThrowIfDisposed();
			_settings.Set(UserPreferenceKeys.AudioVolume, volume);
			_settings.Flush();
			float normalizedVolume = _settings.Get(UserPreferenceKeys.AudioVolume);
			AudioListener.volume = normalizedVolume;
			_volumeSlider.SetValueWithoutNotify(normalizedVolume * 100f);
			RefreshLocalizedText();
		}

		public void SetAnimationsEnabled(bool enabled)
		{
			ThrowIfDisposed();
			_settings.Set(UserPreferenceKeys.AnimationsEnabled, enabled);
			_settings.Flush();
			_animationsToggle.SetValueWithoutNotify(AnimationsEnabled);
			_scene.SetMotionEnabled(AnimationsEnabled);
		}

		public void SetSafeArea(RectOffset insets)
		{
			_safeTop = insets.top;
			_mainPanel.style.paddingBottom = MainPanelBottomPadding + insets.bottom;
			_careerPath.style.paddingBottom = CareerBottomPadding + insets.bottom;
			UpdateSceneInsets();
		}

		public void SetVibrationEnabled(bool enabled)
		{
			ThrowIfDisposed();
			_settings.Set(UserPreferenceKeys.VibrationEnabled, enabled);
			_settings.Flush();
			_vibrationToggle.SetValueWithoutNotify(_settings.Get(UserPreferenceKeys.VibrationEnabled));
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_localization.LocaleChanged -= OnLocaleChanged;
			_menuButton.clicked -= OnMenuButtonClicked;
			_continueButton.clicked -= OnContinueClicked;
			_newGameButton.clicked -= OnNewGameClicked;
			_settingsButton.clicked -= OnSettingsClicked;
			if (_exitButton != null)
			{
				_exitButton.clicked -= OnExitClicked;
			}

			_backButton.clicked -= OnBackClicked;
			_resetButton.clicked -= OnResetClicked;
			_privacyButton.clicked -= OnPrivacyClicked;
			_recoveryRetryButton.clicked -= OnRecoveryRetryClicked;
			_recoveryRestoreButton.clicked -= OnRecoveryRestoreClicked;
			_recoveryMenuButton.clicked -= OnRecoveryMenuClicked;
			_languageField.UnregisterValueChangedCallback(OnLanguageChanged);
			_volumeSlider.UnregisterValueChangedCallback(OnVolumeChanged);
			_vibrationToggle.UnregisterValueChangedCallback(OnVibrationChanged);
			_animationsToggle.UnregisterValueChangedCallback(OnAnimationsChanged);
			_newGameDialog.Dispose();
			_resetDialog.Dispose();
			_backupRecoveryDialog.Dispose();
			_menuButton.RemoveFromHierarchy();
			Root.RemoveFromHierarchy();
		}

		private static VisualElement CreatePanel(string name)
		{
			VisualElement panel = new VisualElement();
			panel.name = name;
			panel.AddToClassList("session-menu-panel");
			panel.AddToClassList("layout-column");
			panel.AddToClassList("surface");
			panel.AddToClassList("padding-4");

			return panel;
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);
			label.AddToClassList("session-menu-label");

			return label;
		}

		private static Button CreateButton(string name, string styleClass)
		{
			Button button = new Button();
			button.name = name;
			button.AddToClassList("button");
			button.AddToClassList(styleClass);
			button.AddToClassList("session-menu-action");

			return button;
		}

		private void OnMenuButtonClicked()
		{
			ShowMenu();
		}

		private void OnContinueClicked()
		{
			ContinueRequested?.Invoke();
		}

		private void OnNewGameClicked()
		{
			_newGameDialog.Show(
				"menu.new-game",
				"menu.new-game.confirmation",
				() => NewGameRequested?.Invoke(),
				() => { });
		}

		private void OnRecoveryRetryClicked()
		{
			RecoveryRetryRequested?.Invoke();
		}

		private void OnRecoveryRestoreClicked()
		{
			if (!_backupAvailable || _busy)
			{
				return;
			}

			_backupRecoveryDialog.Show(
				"menu.recovery.confirmation.title",
				"menu.recovery.confirmation.message",
				OnBackupRecoveryConfirmed,
				OnBackupRecoveryCancelled);
		}

		private void OnRecoveryMenuClicked()
		{
			ShowMenu();
		}

		private void OnBackupRecoveryConfirmed()
		{
			BackupRecoveryConfirmed?.Invoke();
		}

		private void OnBackupRecoveryCancelled()
		{
		}

		private void OnSettingsClicked()
		{
			ShowSettings();
		}

		private void OnExitClicked()
		{
			ExitRequested?.Invoke();
		}

		private void OnBackClicked()
		{
			ShowMenu();
		}

		private void OnPrivacyClicked()
		{
			PrivacyOptionsRequested?.Invoke();
		}

		private void OnResetClicked()
		{
			ShowResetConfirmation();
		}

		private void OnResetDialogConfirmed()
		{
			_isResetConfirmationVisible = false;
			_isSettingsVisible = true;
			ResetConfirmed?.Invoke();
		}

		private void OnResetDialogCancelled()
		{
			_isResetConfirmationVisible = false;
			_isSettingsVisible = true;
		}

		private void OnLanguageChanged(ChangeEvent<string> change)
		{
			int index = _languageField.choices.IndexOf(change.newValue);

			if (index >= 0)
			{
				SelectLocale(GetLocale(index));
			}
		}

		private void OnVolumeChanged(ChangeEvent<float> change)
		{
			SetAudioVolume(change.newValue / 100f);
		}

		private void OnVibrationChanged(ChangeEvent<bool> change)
		{
			SetVibrationEnabled(change.newValue);
		}

		private void OnAnimationsChanged(ChangeEvent<bool> change)
		{
			SetAnimationsEnabled(change.newValue);
		}

		private void UpdateSceneInsets()
		{
			float height = Root.resolvedStyle.height;

			if (_mainPanel.layout.height > 0f && height > 0f)
			{
				_scene.SetInsets(_safeTop + SceneMargin, height - _mainPanel.layout.yMin + SceneMargin);
			}
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			RefreshLocalizedText();
		}

		private void RefreshLocalizedText()
		{
			_menuButton.text = _localization.Get("menu.open");
			_mainTitle.text = _localization.Get("menu.title");
			_continueButton.text = _localization.Get("menu.continue");
			_newGameButton.text = _localization.Get("menu.new-game");
			_settingsButton.text = _localization.Get("menu.settings");
			if (_exitButton != null)
			{
				_exitButton.text = _localization.Get("menu.exit");
			}

			_tagline.text = _localization.Get("menu.tagline");
			RefreshCareerPath();
			_settingsTitle.text = _localization.Get("settings.title");
			_recoveryTitle.text = _localization.Get("menu.recovery.title");
			_recoveryRetryButton.text = _localization.Get("menu.recovery.retry");
			_recoveryRestoreButton.text = _localization.Get("menu.recovery.restore");
			_recoveryMenuButton.text = _localization.Get("menu.recovery.menu");
			_languageField.label = _localization.Get("settings.language");
			_languageField.choices = new List<string>
			{
				_localization.Get("settings.language.english"),
				_localization.Get("settings.language.ukrainian"),
				_localization.Get("settings.language.russian")
			};
			_languageField.SetValueWithoutNotify(_languageField.choices[GetLocaleIndex(_settings.Get(UserPreferenceKeys.Locale))]);
			_volumeLabel.text = _localization.Get(
				"settings.sound-volume",
				Mathf.RoundToInt(_settings.Get(UserPreferenceKeys.AudioVolume) * 100f).ToString(CultureInfo.InvariantCulture));
			_vibrationLabel.text = _localization.Get("settings.vibration");
			_vibrationToggle.SetValueWithoutNotify(_settings.Get(UserPreferenceKeys.VibrationEnabled));
			_animationsLabel.text = _localization.Get("settings.animations");
			_animationsToggle.SetValueWithoutNotify(AnimationsEnabled);
			_backButton.text = _localization.Get("settings.back");
			_resetButton.text = _localization.Get("settings.reset");
			_privacyButton.text = _localization.Get("settings.ad-privacy");
			_creditsLabel.text = _localization.Get("settings.credits.icons");
			_newGameDialog.RefreshLocalizedText();
			_resetDialog.RefreshLocalizedText();
			_backupRecoveryDialog.RefreshLocalizedText();
			SharedUiComponents.SetStatusText(_mainStatus, _mainStatusKey == null ? string.Empty : _localization.Get(_mainStatusKey));
			SharedUiComponents.SetStatusText(_settingsStatus, _settingsStatusKey == null ? string.Empty : _localization.Get(_settingsStatusKey));
			SharedUiComponents.SetStatusText(_recoveryStatus, _recoveryStatusKey == null ? string.Empty : _localization.Get(_recoveryStatusKey));
			_recoveryBackupStatus.text = _recoveryBackupStatusKey == null ? string.Empty : _localization.Get(_recoveryBackupStatusKey);
			_volumeSlider.SetValueWithoutNotify(_settings.Get(UserPreferenceKeys.AudioVolume) * 100f);
			UpdateButtonStates();
		}

		private void RefreshCareerPath()
		{
			_careerPath.Clear();
			bool isVisible = _rankNameKeys.Count > 0 && !_isSettingsVisible && !_isRecoveryVisible;
			_careerPath.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

			for (int index = 0; index < _rankNameKeys.Count; index++)
			{
				VisualElement step = new VisualElement();
				step.AddToClassList("session-menu-rank");
				step.EnableInClassList("session-menu-rank--reached", index <= _currentRankIndex);
				step.EnableInClassList("session-menu-rank--current", index == _currentRankIndex);

				VisualElement dot = new VisualElement();
				dot.AddToClassList("session-menu-rank-dot");
				step.Add(dot);

				Label name = new Label(_localization.Get(_rankNameKeys[index]));
				name.AddToClassList("session-menu-rank-name");
				step.Add(name);
				_careerPath.Add(step);
			}
		}

		private void UpdateButtonStates()
		{
			_continueButton.SetEnabled(_continueAvailable && !_busy);
			_newGameButton.SetEnabled(!_busy);
			_settingsButton.SetEnabled(!_busy);
			if (_exitButton != null)
			{
				_exitButton.SetEnabled(!_busy);
			}

			_backButton.SetEnabled(!_busy);
			_resetButton.SetEnabled(!_busy);
			_privacyButton.SetEnabled(!_busy);
			_recoveryRetryButton.SetEnabled(_isRecoveryVisible && !_busy);
			_recoveryRestoreButton.SetEnabled(_isRecoveryVisible && _backupAvailable && !_busy);
			_recoveryMenuButton.SetEnabled(_isRecoveryVisible && !_busy);
			_resetDialog.SetEnabled(!_busy);
			_backupRecoveryDialog.SetEnabled(!_busy);
			_menuButton.SetEnabled(!_busy);
			_languageField.SetEnabled(!_busy);
			_volumeSlider.SetEnabled(!_busy);
			_vibrationToggle.SetEnabled(!_busy);
			_animationsToggle.SetEnabled(!_busy);
		}

		private void ThrowIfDisposed()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(SessionMenuView));
			}
		}

		private static int GetLocaleIndex(string locale)
		{
			switch (locale)
			{
				case "uk":
					return 1;
				case "ru":
					return 2;
				default:
					return 0;
			}
		}

		private static string GetLocale(int index)
		{
			switch (index)
			{
				case 1:
					return "uk";
				case 2:
					return "ru";
				default:
					return "en";
			}
		}

		private static string GetSaveStatusKey(SaveStatus status)
		{
			switch (status)
			{
				case SaveStatus.Succeeded:
					return null;
				case SaveStatus.NotFound:
					return "menu.error.no-save";
				case SaveStatus.InvalidData:
					return "menu.error.invalid-save";
				case SaveStatus.QuotaExceeded:
					return "menu.error.quota";
				case SaveStatus.Unavailable:
					return "menu.error.unavailable";
				default:
					return "menu.error.failed";
			}
		}

		private static string GetTransitionStatusKey(SessionTransitionStatus status)
		{
			switch (status)
			{
				case SessionTransitionStatus.Cancelled:
					return "menu.error.cancelled";
				case SessionTransitionStatus.Busy:
					return "menu.error.busy";
				case SessionTransitionStatus.NotFound:
					return "menu.error.no-save";
				case SessionTransitionStatus.InvalidData:
					return "menu.error.invalid-save";
				case SessionTransitionStatus.QuotaExceeded:
					return "menu.error.quota";
				case SessionTransitionStatus.Unavailable:
					return "menu.error.unavailable";
				case SessionTransitionStatus.RecoveryUnavailable:
					return "menu.recovery.unavailable";
				default:
					return "menu.error.failed";
			}
		}

		private static string GetBackupStatusKey(SaveStatus status)
		{
			switch (status)
			{
				case SaveStatus.Succeeded:
					return "menu.recovery.backup-available";
				case SaveStatus.NotFound:
					return "menu.recovery.backup-missing";
				case SaveStatus.InvalidData:
					return "menu.recovery.backup-invalid";
				default:
					return "menu.recovery.backup-unavailable";
			}
		}
	}
}