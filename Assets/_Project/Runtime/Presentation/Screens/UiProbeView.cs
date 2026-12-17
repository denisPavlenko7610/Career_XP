using System;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class UiProbeView : IDisposable
	{
		public const string TitleName = "probe-title";
		public const string SampleName = "probe-sample";
		public const string TapButtonName = "probe-tap";
		public const string LanguageButtonName = "probe-language";
		public const string TapsName = "probe-taps";
		public const string InputName = "probe-input";
		public const string SizeName = "probe-size";
		public const string WarningContainerName = "probe-warning";
		public const string WarningIconName = "probe-warning-icon";
		public const string WarningMessageName = "probe-warning-message";
		public const string ListName = "probe-list";
		public const int RowCount = 100;

		private readonly VisualElement _root;
		private readonly ILocalizationService _localization;
		private readonly Label _title;
		private readonly Label _sample;
		private readonly Button _tapButton;
		private readonly Button _languageButton;
		private readonly Label _taps;
		private readonly Label _input;
		private readonly Label _size;
		private readonly VisualElement _warningContainer;
		private readonly Label _warningIcon;
		private readonly Label _warningMessage;
		private readonly ListView _list;
		private int _tapCount;
		private string _lastInput = "-";
		private SaveStatus? _saveStatus = SaveStatus.Failed;

		public UiProbeView(VisualElement root, ILocalizationService localization)
		{
			_root = root ?? throw new ArgumentNullException(nameof(root));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));

			_title = Require<Label>(TitleName);
			_sample = Require<Label>(SampleName);
			_tapButton = Require<Button>(TapButtonName);
			_languageButton = Require<Button>(LanguageButtonName);
			_taps = Require<Label>(TapsName);
			_input = Require<Label>(InputName);
			_size = Require<Label>(SizeName);
			_warningContainer = Require<VisualElement>(WarningContainerName);
			_warningIcon = Require<Label>(WarningIconName);
			_warningMessage = Require<Label>(WarningMessageName);
			_list = Require<ListView>(ListName);

			string[] rows = new string[RowCount];

			for (int i = 0; i < RowCount; i++)
			{
				rows[i] = (i + 1).ToString();
			}

			_list.itemsSource = rows;
			_list.makeItem = MakeRow;
			_list.bindItem = BindRow;

			_tapButton.clicked += Tap;
			_languageButton.clicked += CycleLanguage;
			_root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			_root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			_localization.LocaleChanged += OnLocaleChanged;

			Refresh();
		}

		public int TapCount
		{
			get { return _tapCount; }
		}

		public string LastInput
		{
			get { return _lastInput; }
		}

		public void Refresh()
		{
			_title.text = _localization.Get("probe.title");
			_sample.text = _localization.Get("probe.sample");
			_tapButton.text = _localization.Get("probe.tap");
			_languageButton.text = _localization.Get("probe.language", _localization.CurrentLocale);
			_taps.text = _localization.Get("probe.taps", _tapCount);
			_input.text = _localization.Get("probe.input", _lastInput);
			_warningIcon.text = _localization.Get("ui.warning.icon");
			ApplySaveStatus();
			_list.RefreshItems();
			RefreshSize();
		}

		public void ShowSaveStatus(SaveStatus? status)
		{
			_saveStatus = status;
			ApplySaveStatus();
		}

		public void Dispose()
		{
			_tapButton.clicked -= Tap;
			_languageButton.clicked -= CycleLanguage;
			_root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			_root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			_localization.LocaleChanged -= OnLocaleChanged;
		}

		public void ApplySafeArea(Rect safeArea, Vector2 screenSize)
		{
			float width = _root.resolvedStyle.width;
			float height = _root.resolvedStyle.height;

			if (float.IsNaN(width) || float.IsNaN(height) || screenSize.x <= 0f || screenSize.y <= 0f)
			{
				return;
			}

			float scaleX = width / screenSize.x;
			float scaleY = height / screenSize.y;

			_root.style.paddingLeft = safeArea.xMin * scaleX;
			_root.style.paddingRight = (screenSize.x - safeArea.xMax) * scaleX;
			_root.style.paddingBottom = safeArea.yMin * scaleY;
			_root.style.paddingTop = (screenSize.y - safeArea.yMax) * scaleY;
		}

		private T Require<T>(string name) where T : VisualElement
		{
			T element = _root.Q<T>(name);

			if (element == null)
			{
				throw new InvalidOperationException("Probe screen is missing element " + name);
			}

			return element;
		}

		private VisualElement MakeRow()
		{
			Label label = new Label();
			label.AddToClassList("probe-row");

			return label;
		}

		private void BindRow(VisualElement element, int index)
		{
			((Label)element).text = _localization.Get("probe.row", index + 1);
		}

		public void Tap()
		{
			_tapCount++;
			_taps.text = _localization.Get("probe.taps", _tapCount);
		}

		public void CycleLanguage()
		{
			string[] locales = new string[_localization.AvailableLocales.Count];
			int index = 0;
			int current = 0;

			foreach (string locale in _localization.AvailableLocales)
			{
				if (locale == _localization.CurrentLocale)
				{
					current = index;
				}

				locales[index++] = locale;
			}

			_localization.SetLocaleAsync(locales[(current + 1) % locales.Length]);
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			_lastInput = evt.pointerType;
			_input.text = _localization.Get("probe.input", _lastInput);
		}

		private void OnGeometryChanged(GeometryChangedEvent evt)
		{
			RefreshSize();
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			Refresh();
		}

		private void RefreshSize()
		{
			_size.text = _localization.Get("probe.size", Mathf.RoundToInt(_root.resolvedStyle.width), Mathf.RoundToInt(_root.resolvedStyle.height));
		}

		private void ApplySaveStatus()
		{
			if (!_saveStatus.HasValue || _saveStatus.Value == SaveStatus.Succeeded)
			{
				_warningContainer.style.display = DisplayStyle.None;

				return;
			}

			string key = _saveStatus.Value == SaveStatus.QuotaExceeded
				? "save.error.quota"
				: _saveStatus.Value == SaveStatus.Unavailable
					? "save.error.unavailable"
					: "save.error.failed";

			_warningContainer.style.display = DisplayStyle.Flex;
			_warningMessage.text = _localization.Get(key);
		}
	}
}
