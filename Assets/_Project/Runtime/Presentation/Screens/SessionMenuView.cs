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
		public const string LanguageFieldName = "session-menu-language";
		public const string VolumeSliderName = "session-menu-volume";
		public const string VibrationToggleName = "session-menu-vibration";
		public const string ResetButtonName = "session-menu-reset";
		public const string ConfirmResetButtonName = "session-menu-reset-confirm";
		public const string CancelResetButtonName = "session-menu-reset-cancel";
		public const string MainStatusName = "session-menu-main-status";
		public const string SettingsStatusName = "session-menu-settings-status";

		private readonly ILocalizationService _localization;
		private readonly ISettingsService _settings;
		private readonly Button _menuButton;
		private readonly Button _continueButton;
		private readonly Button _newGameButton;
		private readonly Button _settingsButton;
		private readonly Button _backButton;
		private readonly Button _resetButton;
		private readonly Button _confirmResetButton;
		private readonly Button _cancelResetButton;
		private readonly DropdownField _languageField;
		private readonly Slider _volumeSlider;
		private readonly Label _volumeLabel;
		private readonly Toggle _vibrationToggle;
		private readonly Label _vibrationLabel;
		private readonly Label _mainTitle;
		private readonly Label _settingsTitle;
		private readonly Label _resetTitle;
		private readonly Label _resetMessage;
		private readonly Label _mainStatus;
		private readonly Label _settingsStatus;
		private readonly VisualElement _mainPanel;
		private readonly VisualElement _settingsPanel;
		private readonly VisualElement _resetPanel;
		private bool _continueAvailable;
		private bool _busy;
		private bool _isSettingsVisible;
		private bool _isResetConfirmationVisible;
		private bool _disposed;
		private string _mainStatusKey;
		private string _settingsStatusKey;

		public SessionMenuView(VisualElement root, ILocalizationService localization, ISettingsService settings)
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
			_mainStatus = CreateLabel(MainStatusName, "text-warning");
			_mainStatus.AddToClassList("session-menu-status");
			_mainPanel.Add(_mainTitle);
			_mainPanel.Add(_continueButton);
			_mainPanel.Add(_newGameButton);
			_mainPanel.Add(_settingsButton);
			_mainPanel.Add(_mainStatus);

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
			_backButton = CreateButton("session-menu-back", "button-secondary");
			_resetButton = CreateButton(ResetButtonName, "button-destructive");
			_settingsStatus = CreateLabel(SettingsStatusName, "text-warning");
			_settingsStatus.AddToClassList("session-menu-status");
			_settingsPanel.Add(_settingsTitle);
			_settingsPanel.Add(_languageField);
			_settingsPanel.Add(_volumeLabel);
			_settingsPanel.Add(_volumeSlider);
			_settingsPanel.Add(vibrationRow);
			_settingsPanel.Add(_settingsStatus);
			_settingsPanel.Add(_resetButton);
			_settingsPanel.Add(_backButton);

			_resetPanel = CreatePanel("session-menu-reset-panel");
			_resetTitle = CreateLabel("session-menu-reset-title", "text-title");
			_resetMessage = CreateLabel("session-menu-reset-message", "text-body");
			_confirmResetButton = CreateButton(ConfirmResetButtonName, "button-destructive");
			_cancelResetButton = CreateButton(CancelResetButtonName, "button-secondary");
			_resetPanel.Add(_resetTitle);
			_resetPanel.Add(_resetMessage);
			_resetPanel.Add(_confirmResetButton);
			_resetPanel.Add(_cancelResetButton);

			Root.Add(_mainPanel);
			Root.Add(_settingsPanel);
			Root.Add(_resetPanel);
			root.Add(Root);

			_continueButton.clicked += OnContinueClicked;
			_newGameButton.clicked += OnNewGameClicked;
			_settingsButton.clicked += OnSettingsClicked;
			_backButton.clicked += OnBackClicked;
			_resetButton.clicked += OnResetClicked;
			_confirmResetButton.clicked += OnConfirmResetClicked;
			_cancelResetButton.clicked += OnCancelResetClicked;
			_localization.LocaleChanged += OnLocaleChanged;

			AudioListener.volume = _settings.Get(UserPreferenceKeys.AudioVolume);
			RefreshLocalizedText();
			ShowMenu();
		}

		public event Action ContinueRequested;
		public event Action NewGameRequested;
		public event Action ResetConfirmed;

		public VisualElement Root { get; }

		public bool IsVisible { get; private set; }

		public void SetContinueStatus(SaveStatus status)
		{
			_continueAvailable = status == SaveStatus.Succeeded;
			_mainStatusKey = status == SaveStatus.Succeeded
				? null
				: GetSaveStatusKey(status);
			RefreshLocalizedText();
			UpdateButtonStates();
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

			if (_isSettingsVisible)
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
			_isResetConfirmationVisible = false;
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.Flex;
			_settingsPanel.style.display = DisplayStyle.None;
			_resetPanel.style.display = DisplayStyle.None;
		}

		public void ShowSettings()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = true;
			_isResetConfirmationVisible = false;
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.None;
			_settingsPanel.style.display = DisplayStyle.Flex;
			_resetPanel.style.display = DisplayStyle.None;
		}

		public void ShowResetConfirmation()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = true;
			_isSettingsVisible = false;
			_isResetConfirmationVisible = true;
			Root.style.display = DisplayStyle.Flex;
			_mainPanel.style.display = DisplayStyle.None;
			_settingsPanel.style.display = DisplayStyle.None;
			_resetPanel.style.display = DisplayStyle.Flex;
		}

		public void CancelReset()
		{
			if (!_isResetConfirmationVisible || _disposed)
			{
				return;
			}

			_isResetConfirmationVisible = false;
			_isSettingsVisible = true;
			_settingsPanel.style.display = DisplayStyle.Flex;
			_resetPanel.style.display = DisplayStyle.None;
		}

		public void ConfirmReset()
		{
			if (!_isResetConfirmationVisible || _disposed)
			{
				return;
			}

			_isResetConfirmationVisible = false;
			_isSettingsVisible = true;
			_settingsPanel.style.display = DisplayStyle.Flex;
			_resetPanel.style.display = DisplayStyle.None;
			ResetConfirmed?.Invoke();
		}

		public void Hide()
		{
			if (_disposed)
			{
				return;
			}

			IsVisible = false;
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
			_backButton.clicked -= OnBackClicked;
			_resetButton.clicked -= OnResetClicked;
			_confirmResetButton.clicked -= OnConfirmResetClicked;
			_cancelResetButton.clicked -= OnCancelResetClicked;
			_languageField.UnregisterValueChangedCallback(OnLanguageChanged);
			_volumeSlider.UnregisterValueChangedCallback(OnVolumeChanged);
			_vibrationToggle.UnregisterValueChangedCallback(OnVibrationChanged);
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
			NewGameRequested?.Invoke();
		}

		private void OnSettingsClicked()
		{
			ShowSettings();
		}

		private void OnBackClicked()
		{
			ShowMenu();
		}

		private void OnResetClicked()
		{
			ShowResetConfirmation();
		}

		private void OnConfirmResetClicked()
		{
			ConfirmReset();
		}

		private void OnCancelResetClicked()
		{
			CancelReset();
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
			_settingsTitle.text = _localization.Get("settings.title");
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
			_backButton.text = _localization.Get("settings.back");
			_resetButton.text = _localization.Get("settings.reset");
			_resetTitle.text = _localization.Get("settings.reset.title");
			_resetMessage.text = _localization.Get("settings.reset.confirmation");
			_confirmResetButton.text = _localization.Get("settings.reset.confirm");
			_cancelResetButton.text = _localization.Get("settings.reset.cancel");
			_mainStatus.text = _mainStatusKey == null ? string.Empty : _localization.Get(_mainStatusKey);
			_settingsStatus.text = _settingsStatusKey == null ? string.Empty : _localization.Get(_settingsStatusKey);
			_volumeSlider.SetValueWithoutNotify(_settings.Get(UserPreferenceKeys.AudioVolume) * 100f);
			UpdateButtonStates();
		}

		private void UpdateButtonStates()
		{
			_continueButton.SetEnabled(_continueAvailable && !_busy);
			_newGameButton.SetEnabled(!_busy);
			_settingsButton.SetEnabled(!_busy);
			_backButton.SetEnabled(!_busy);
			_resetButton.SetEnabled(!_busy);
			_confirmResetButton.SetEnabled(!_busy);
			_cancelResetButton.SetEnabled(!_busy);
			_menuButton.SetEnabled(!_busy);
			_languageField.SetEnabled(!_busy);
			_volumeSlider.SetEnabled(!_busy);
			_vibrationToggle.SetEnabled(!_busy);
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
				default:
					return "menu.error.failed";
			}
		}
	}
}