using System.Collections;
using System.Collections.Generic;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static CareerXP.Tests.SessionShellTestSupport;

namespace CareerXP.Tests
{
	public sealed class SessionShellPortraitLayoutTests
	{
		private const float Tolerance = 1f;
		private const float MinimumTouchSize = 43f;

		private PanelSettings _panelSettings;
		private RenderTexture _target;
		private Vector2Int _originalResolution;
		private VisualElement _shellRoot;

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			if (_panelSettings != null)
			{
				_panelSettings.targetTexture = null;
				_panelSettings.referenceResolution = _originalResolution;
				_panelSettings = null;
			}

			if (_target != null)
			{
				_target.Release();
				Object.Destroy(_target);
				_target = null;
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator Shell_PortraitScreen_ShowsEveryPageWithoutOverlap(
			[Values("360x640", "390x844", "800x1280")] string size
		)
		{
			string[] parts = size.Split('x');
			Vector2Int pixels = new Vector2Int(int.Parse(parts[0]), int.Parse(parts[1]));
			yield return OpenMain();

			SessionShellScreen shell = FindShell();
			UIDocument document = shell.GetComponent<UIDocument>();
			_shellRoot = document.rootVisualElement.Q<VisualElement>(className: "shell-root");
			_panelSettings = document.panelSettings;
			_originalResolution = _panelSettings.referenceResolution;
			_target = new RenderTexture(pixels.x, pixels.y, 24);
			_panelSettings.targetTexture = _target;
			_panelSettings.referenceResolution = ScreenLayout.GetReferenceResolution(pixels, 0f);

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ClassicCatalog catalog = scope.Container.Resolve<ClassicCatalogProvider>().Catalog;
			GameState state = GameState.StartNew(
				new StartingConfig(5000000, 0, 0, 60, 70, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				CreateEquipment(catalog, 1),
				new SoftwareState(catalog.Software),
				new CourseState(catalog.Courses));
			scope.Container.Resolve<GameSession>().ReplaceState(new GameSessionState(state, 17, 1));
			shell.Menu.Hide();
			yield return WaitForLayout();

			Assert.AreEqual(ScreenLayout.IsTablet(pixels, 0f), _shellRoot.ClassListContains("shell-root--tablet"));
			AssertPage(size + " room");

			foreach (string dockButton in new[] { "work", "study", "pc", "life", "city" })
			{
				Submit(_shellRoot.Q<Button>("room-dock-" + dockButton));
				yield return WaitForLayout();

				AssertPage(size + " section " + dockButton);
			}

			VisualElement header = _shellRoot.Q<VisualElement>(className: "shell-header");
			VisualElement body = _shellRoot.Q<VisualElement>(className: "shell-body");
			VisualElement navigation = _shellRoot.Q<VisualElement>(className: "shell-navigation");

			foreach (string tab in new[] { "profile", "finance", "pc", "software", "career", "life" })
			{
				Submit(_shellRoot.Q<Button>(SessionShellView.TabButtonPrefix + tab));
				yield return WaitForLayout();

				string page = size + " tab " + tab;
				Assert.LessOrEqual(header.worldBound.yMax, body.worldBound.yMin + Tolerance, page);
				Assert.LessOrEqual(body.worldBound.yMax, navigation.worldBound.yMin + Tolerance, page);
				Assert.LessOrEqual(navigation.worldBound.yMax, _shellRoot.worldBound.yMax + Tolerance, page);
				AssertPage(page);
			}
		}

		private static IEnumerator WaitForLayout()
		{
			for (int frame = 0; frame < 4; frame++)
			{
				yield return null;
			}
		}

		private void AssertPage(string page)
		{
			List<string> problems = new List<string>();
			int visibleTexts = CollectProblems(_shellRoot, problems);

			Assert.Greater(visibleTexts, 5, page + " must show its content");
			CollectionAssert.IsEmpty(problems, page);
		}

		private int CollectProblems(VisualElement element, List<string> problems)
		{
			if (element.resolvedStyle.display == DisplayStyle.None)
			{
				return 0;
			}

			int visibleTexts = 0;
			Rect bounds = element.worldBound;
			TextElement text = element as TextElement;

			if (text != null && !string.IsNullOrEmpty(text.text) && bounds.width > 0f)
			{
				visibleTexts++;

				if (bounds.xMin < _shellRoot.worldBound.xMin - Tolerance || bounds.xMax > _shellRoot.worldBound.xMax + Tolerance)
				{
					problems.Add("Outside the screen: " + Describe(text));
				}

				if (element is Button && (bounds.width < MinimumTouchSize || bounds.height < MinimumTouchSize))
				{
					problems.Add("Too small to touch: " + Describe(text));
				}
			}

			ScrollView scroll = element as ScrollView;

			if (scroll != null && scroll.mode == ScrollViewMode.Horizontal)
			{
				return visibleTexts;
			}

			List<Button> buttons = new List<Button>();

			foreach (VisualElement child in element.hierarchy.Children())
			{
				visibleTexts += CollectProblems(child, problems);
				Button button = child as Button;

				if (button == null || button.resolvedStyle.display == DisplayStyle.None)
				{
					continue;
				}

				foreach (Button other in buttons)
				{
					float width = Mathf.Min(button.worldBound.xMax, other.worldBound.xMax) - Mathf.Max(button.worldBound.xMin, other.worldBound.xMin);
					float height = Mathf.Min(button.worldBound.yMax, other.worldBound.yMax) - Mathf.Max(button.worldBound.yMin, other.worldBound.yMin);

					if (width > Tolerance && height > Tolerance)
					{
						problems.Add("Overlap: " + Describe(button) + " and " + Describe(other));
					}
				}

				buttons.Add(button);
			}

			return visibleTexts;
		}

		private static string Describe(TextElement element)
		{
			return element.name + " '" + element.text + "' " + element.worldBound;
		}
	}
}
