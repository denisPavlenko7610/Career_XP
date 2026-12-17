using System;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public enum NeedBarDirection
	{
		HigherIsBetter,
		LowerIsBetter
	}

	public sealed class NeedBarView
	{
		public const string ValueSuffix = "-value";
		public const string BarSuffix = "-bar";
		public const string DirectionSuffix = "-direction";
		public const string DirectionGlyphSuffix = "-glyph";
		public const string DirectionLabelSuffix = "-label";
		public const string StatusSuffix = "-status";
		public const string StatusIconSuffix = "-icon";
		public const string StatusGlyphSuffix = "-glyph";
		public const string StatusLabelSuffix = "-label";

		private readonly ILocalizationService _localization;
		private readonly string _labelKey;
		private readonly NeedBarDirection _direction;
		private readonly ProgressBar _bar;
		private readonly Label _value;
		private readonly Label _directionGlyph;
		private readonly Label _directionLabel;
		private readonly VisualElement _statusIndicator;
		private readonly VisualElement _statusIcon;
		private readonly Label _statusGlyph;
		private readonly Label _statusLabel;
		private string _statusClass = "ui-status-icon--neutral";
		private int _currentValue;
		private int _maximum;
		private bool _hasValue;

		public NeedBarView(
			VisualElement parent,
			string name,
			string labelKey,
			NeedBarDirection direction,
			ILocalizationService localization
		)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("A need bar name is required", nameof(name));
			}

			if (string.IsNullOrWhiteSpace(labelKey))
			{
				throw new ArgumentException("A need bar label key is required", nameof(labelKey));
			}

			if (localization == null)
			{
				throw new ArgumentNullException(nameof(localization));
			}

			GetDirectionKey(direction);

			_labelKey = labelKey;
			_direction = direction;
			_localization = localization;

			VisualElement root = new VisualElement();
			root.name = name;
			root.AddToClassList("ui-need-bar");
			root.AddToClassList("layout-column");

			_bar = new ProgressBar();
			_bar.name = name + BarSuffix;
			_bar.lowValue = 0;
			_bar.highValue = 100;
			_bar.AddToClassList("ui-need-bar-progress");

			_value = new Label();
			_value.name = name + ValueSuffix;
			_value.AddToClassList("ui-need-bar-value");
			_value.AddToClassList("text-secondary");

			VisualElement directionRow = new VisualElement();
			directionRow.name = name + DirectionSuffix;
			directionRow.AddToClassList("ui-need-bar-direction");
			directionRow.AddToClassList("layout-row");

			_directionGlyph = new Label();
			_directionGlyph.name = name + DirectionSuffix + DirectionGlyphSuffix;
			_directionGlyph.AddToClassList("ui-need-bar-direction-glyph");

			_directionLabel = new Label();
			_directionLabel.name = name + DirectionSuffix + DirectionLabelSuffix;
			_directionLabel.AddToClassList("ui-need-bar-direction-label");
			_directionLabel.AddToClassList("text-secondary");

			directionRow.Add(_directionGlyph);
			directionRow.Add(_directionLabel);
			root.Add(_bar);
			root.Add(_value);
			root.Add(directionRow);

			_statusIndicator = SharedUiComponents.CreateStatusIcon(
				root,
				name + StatusSuffix,
				UiStatusKind.Neutral,
				_localization.Get("ui.need.status.unavailable"));
			_statusIcon = _statusIndicator.Q<VisualElement>(name + StatusSuffix + StatusIconSuffix);
			_statusGlyph = _statusIcon.Q<Label>(name + StatusSuffix + StatusGlyphSuffix);
			_statusLabel = _statusIndicator.Q<Label>(name + StatusSuffix + StatusLabelSuffix);

			parent.Add(root);
			Clear();
		}

		public void SetValue(int value, int maximum)
		{
			_currentValue = value;
			_maximum = maximum;
			_hasValue = true;
			RefreshLocalizedText();
		}

		public void Clear()
		{
			_hasValue = false;
			RefreshLocalizedText();
		}

		public void RefreshLocalizedText()
		{
			_bar.title = _localization.Get(_labelKey);
			_directionGlyph.text = _direction == NeedBarDirection.HigherIsBetter ? "↑" : "↓";
			_directionLabel.text = _localization.Get(GetDirectionKey(_direction));
			_directionLabel.tooltip = _directionLabel.text;

			if (!_hasValue)
			{
				_value.text = _localization.Get("profile.value.unavailable");
				_bar.lowValue = 0;
				_bar.highValue = 100;
				_bar.value = 0;
				SetStatus(false, "ui.need.status.unavailable");
				return;
			}

			bool isValid = _maximum > 0 && _currentValue >= 0 && _currentValue <= _maximum;
			_value.text = _localization.Get(
				"ui.need.value",
				_currentValue.ToString(CultureInfo.InvariantCulture),
				_maximum.ToString(CultureInfo.InvariantCulture));
			_bar.lowValue = 0;
			_bar.highValue = _maximum > 0 ? _maximum : 100;
			_bar.value = _maximum > 0 ? Math.Max(0, Math.Min(_maximum, _currentValue)) : 0;

			SetStatus(!isValid, isValid ? "ui.need.status.valid" : "ui.need.status.invalid");
		}

		private void SetStatus(bool invalid, string statusKey)
		{
			string nextClass = invalid ? "ui-status-icon--warning" : "ui-status-icon--neutral";

			if (_statusClass != nextClass)
			{
				_statusIcon.RemoveFromClassList(_statusClass);
				_statusIcon.AddToClassList(nextClass);
				_statusClass = nextClass;
			}

			_statusGlyph.text = invalid ? "!" : "i";
			_statusLabel.text = _localization.Get(statusKey);
			_statusIndicator.tooltip = _statusLabel.text;
		}

		private static string GetDirectionKey(NeedBarDirection direction)
		{
			switch (direction)
			{
				case NeedBarDirection.HigherIsBetter:
					return "ui.need.direction.higher";
				case NeedBarDirection.LowerIsBetter:
					return "ui.need.direction.lower";
				default:
					throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown need bar direction");
			}
		}
	}
}