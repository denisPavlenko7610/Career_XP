using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace CareerXP.Presentation
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class UiProbeScreen : MonoBehaviour
	{
		private ILocalizationService _localization;
		private UiProbeView _view;
		private Rect _lastSafeArea;
		private Vector2Int _lastScreen;

		[Inject]
		public void Construct(ILocalizationService localization)
		{
			_localization = localization;
		}

		private void Start()
		{
			UIDocument document = GetComponent<UIDocument>();
			_view = new UiProbeView(document.rootVisualElement, _localization);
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
			_view?.Dispose();
		}

		private void ApplySafeArea()
		{
			_lastSafeArea = Screen.safeArea;
			_lastScreen = new Vector2Int(Screen.width, Screen.height);
			_view.ApplySafeArea(_lastSafeArea, new Vector2(Screen.width, Screen.height));
		}
	}
}
