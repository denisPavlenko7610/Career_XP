using System;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class ConfirmationDialogView : IDisposable
	{
		public const string OverlayClassName = "confirmation-dialog-overlay";

		private const string DefaultConfirmKey = "ui.confirmation.confirm";
		private const string DefaultCancelKey = "ui.confirmation.cancel";

		private readonly VisualElement _host;
		private readonly ILocalizationService _localization;
		private readonly string _confirmKey;
		private readonly string _cancelKey;
		private readonly VisualElement _root;
		private readonly Label _title;
		private readonly Label _message;
		private readonly VisualElement _picture;
		private readonly VisualElement _comparison;
		private readonly Button _confirmButton;
		private readonly Button _cancelButton;
		private readonly bool _singleAction;
		private VisualElement _returnFocus;
		private string _titleKey;
		private string _messageKey;
		private object[] _messageArguments;
		private Action _confirmed;
		private Action _cancelled;
		private bool _isOpen;
		private bool _disposed;

		public ConfirmationDialogView(
			VisualElement host,
			ILocalizationService localization,
			string rootName,
			string titleName,
			string messageName,
			string confirmButtonName,
			string cancelButtonName,
			bool destructiveConfirm = false,
			string confirmLabelKey = null,
			string cancelLabelKey = null,
			bool singleAction = false
		)
		{
			_host = host ?? throw new ArgumentNullException(nameof(host));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_confirmKey = confirmLabelKey ?? DefaultConfirmKey;
			_cancelKey = cancelLabelKey ?? DefaultCancelKey;
			_singleAction = singleAction;
			_root = new VisualElement();
			_root.name = rootName;
			_root.AddToClassList(OverlayClassName);
			_root.pickingMode = PickingMode.Position;
			VisualElement panel = new VisualElement();
			panel.AddToClassList("confirmation-dialog-panel");
			_picture = new VisualElement();
			_picture.AddToClassList("confirmation-dialog-picture");
			_picture.style.display = DisplayStyle.None;
			panel.Add(_picture);
			_title = CreateLabel(panel, titleName, "confirmation-dialog-title");
			_message = CreateLabel(panel, messageName, "confirmation-dialog-message");
			_comparison = new VisualElement();
			_comparison.AddToClassList("confirmation-dialog-comparison");
			_comparison.style.display = DisplayStyle.None;
			panel.Add(_comparison);
			VisualElement actions = new VisualElement();
			actions.AddToClassList("confirmation-dialog-actions");
			_confirmButton = new Button(Confirm);
			_confirmButton.name = confirmButtonName;
			_confirmButton.AddToClassList("button");
			_confirmButton.AddToClassList(destructiveConfirm ? "button-destructive" : "button-primary");
			_confirmButton.AddToClassList("confirmation-dialog-button");
			_cancelButton = new Button(Cancel);
			_cancelButton.name = cancelButtonName;
			_cancelButton.AddToClassList("button");
			_cancelButton.AddToClassList("button-secondary");
			_cancelButton.AddToClassList("confirmation-dialog-button");
			actions.Add(_confirmButton);
			if (!_singleAction)
			{
				actions.Add(_cancelButton);
			}
			panel.Add(actions);
			_root.Add(panel);
			_root.style.display = DisplayStyle.None;
			_root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			_root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			_root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
			_root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			_host.Add(_root);
			_localization.LocaleChanged += OnLocaleChanged;
			RefreshLocalizedText();
		}

		public bool IsOpen => _isOpen;

		public void Show(string titleKey, string messageKey, Action confirmed, Action cancelled, params object[] messageArguments)
		{
			if (_disposed || _isOpen)
			{
				return;
			}

			_titleKey = titleKey;
			_messageKey = messageKey;
			_messageArguments = messageArguments == null ? new object[0] : (object[])messageArguments.Clone();
			_confirmed = confirmed;
			_cancelled = cancelled;
			_returnFocus = _host.focusController == null
				? null
				: _host.focusController.focusedElement as VisualElement;
			_isOpen = true;
			_root.style.display = DisplayStyle.Flex;
			RefreshLocalizedText();
			(_singleAction ? _confirmButton : _cancelButton).Focus();
		}

		public void SetItemPicture(string picture)
		{
			SetPicture("item");
			_picture.AddToClassList("room-item--" + picture);
		}

		public void SetPicture(string theme)
		{
			_picture.ClearClassList();
			_picture.AddToClassList("confirmation-dialog-picture");
			_picture.AddToClassList("confirmation-dialog-picture--" + theme);
			_picture.style.display = DisplayStyle.Flex;
		}

		public void ShowComparison(string beforeTitle, string before, string afterTitle, string after)
		{
			if (!_isOpen)
			{
				return;
			}

			_comparison.Clear();
			_comparison.Add(CreateColumn(beforeTitle, before, "confirmation-dialog-column--before"));
			_comparison.Add(CreateColumn(afterTitle, after, "confirmation-dialog-column--after"));
			_comparison.style.display = DisplayStyle.Flex;
		}

		public void SetEnabled(bool enabled)
		{
			_confirmButton.SetEnabled(enabled);
			_cancelButton.SetEnabled(enabled);
		}

		public void RefreshLocalizedText()
		{
			_confirmButton.text = _localization.Get(_confirmKey);
			_cancelButton.text = _localization.Get(_cancelKey);
			_title.text = _titleKey == null ? string.Empty : _localization.Get(_titleKey);
			_message.text = _messageKey == null
				? string.Empty
				: _localization.Get(_messageKey, _messageArguments ?? new object[0]);
		}

		public void Confirm()
		{
			if (!_isOpen)
			{
				return;
			}

			Action confirmed = _confirmed;
			Close(true);
			confirmed?.Invoke();
		}

		public void Cancel()
		{
			if (!_isOpen)
			{
				return;
			}

			Action cancelled = _cancelled;
			Close(true);
			cancelled?.Invoke();
		}

		public void Dismiss()
		{
			if (_isOpen)
			{
				Close(false);
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_localization.LocaleChanged -= OnLocaleChanged;
			_root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
			_root.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
			_root.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
			_root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			Close(false);
			_root.RemoveFromHierarchy();
		}

		private static Label CreateLabel(VisualElement parent, string name, string className)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(className);
			parent.Add(label);

			return label;
		}

		private static VisualElement CreateColumn(string title, string text, string modifier)
		{
			VisualElement column = new VisualElement();
			column.AddToClassList("confirmation-dialog-column");
			column.AddToClassList(modifier);

			Label heading = new Label(title);
			heading.AddToClassList("confirmation-dialog-column-title");
			column.Add(heading);

			Label body = new Label(text);
			body.AddToClassList("confirmation-dialog-column-text");
			column.Add(body);

			return column;
		}

		private void OnKeyDown(KeyDownEvent evt)
		{
			if (!_isOpen)
			{
				return;
			}

			if (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Backspace)
			{
				evt.PreventDefault();
				evt.StopImmediatePropagation();
				Cancel();

				return;
			}

			if (evt.keyCode == KeyCode.Tab)
			{
				evt.PreventDefault();
				evt.StopImmediatePropagation();
				ToggleFocus();
			}
		}

		private void OnNavigationMove(NavigationMoveEvent evt)
		{
			if (!_isOpen)
			{
				return;
			}

			ToggleFocus();
			evt.PreventDefault();
			evt.StopImmediatePropagation();
		}

		private void OnNavigationCancel(NavigationCancelEvent evt)
		{
			if (!_isOpen)
			{
				return;
			}

			evt.PreventDefault();
			evt.StopImmediatePropagation();
			Cancel();
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			if (_isOpen && evt.target == _root)
			{
				evt.StopImmediatePropagation();
			}
		}

		private void OnLocaleChanged(LocaleChanged change)
		{
			RefreshLocalizedText();
		}

		private void ToggleFocus()
		{
			Focusable focusedElement = _host.focusController == null
				? null
				: _host.focusController.focusedElement;

			if (_singleAction || focusedElement == _cancelButton)
			{
				_confirmButton.Focus();
			}
			else
			{
				_cancelButton.Focus();
			}
		}

		private void Close(bool restoreFocus)
		{
			_isOpen = false;
			_root.style.display = DisplayStyle.None;
			_comparison.Clear();
			_comparison.style.display = DisplayStyle.None;
			_confirmed = null;
			_cancelled = null;
			_titleKey = null;
			_messageKey = null;
			_messageArguments = null;

			if (restoreFocus
				&& _returnFocus != null
				&& _returnFocus.panel == _root.panel
				&& _returnFocus.enabledInHierarchy
				&& _returnFocus.visible)
			{
				_returnFocus.Focus();
			}

			_returnFocus = null;
			RefreshLocalizedText();
		}
	}
}