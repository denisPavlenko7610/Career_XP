using RD.Localization;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class UiProbeScreen : MonoBehaviour
	{
		private ILocalizationService _localization;
		private AutoSaveCommandService _autoSaveCommandService;
		private UiProbeView _view;
		private Rect _lastSafeArea;
		private Vector2Int _lastScreen;

		[Inject]
		public void Construct(ILocalizationService localization, AutoSaveCommandService autoSaveCommandService)
		{
			_localization = localization;
			_autoSaveCommandService = autoSaveCommandService;
		}

		private void Start()
		{
			UIDocument document = GetComponent<UIDocument>();
			_view = new UiProbeView(document.rootVisualElement, _localization);
			_autoSaveCommandService.SaveStatusChanged += OnSaveStatusChanged;
			ApplySafeArea();
		}

		private void Update()
		{
			if (_view == null)
			{
				return;
			}

			if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
			{
				ApplySafeArea();
			}
		}

		private void OnDestroy()
		{
			if (_autoSaveCommandService != null)
			{
				_autoSaveCommandService.SaveStatusChanged -= OnSaveStatusChanged;
			}

			_view?.Dispose();
		}

		private void OnSaveStatusChanged(SaveStatus? status)
		{
			_view?.ShowSaveStatus(status);
		}

		private void ApplySafeArea()
		{
			_lastSafeArea = Screen.safeArea;
			_lastScreen = new Vector2Int(Screen.width, Screen.height);
			_view.ApplySafeArea(_lastSafeArea, new Vector2(Screen.width, Screen.height));
		}
	}
}
