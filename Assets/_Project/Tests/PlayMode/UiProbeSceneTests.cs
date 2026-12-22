using System;
using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace CareerXP.Tests
{
	public sealed class UiProbeSceneTests
	{
		private const string ProbeScene = "UiProbe";

		private static VisualElement Root()
		{
			return UnityEngine.Object.FindObjectsByType<UIDocument>()[0].rootVisualElement;
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static void PointerDown(Button button)
		{
			Vector2 position = button.worldBound.center;
			Event mouseDown = new Event
			{
				type = EventType.MouseDown,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerDownEvent pointerDown = PointerDownEvent.GetPooled(mouseDown))
			{
				pointerDown.target = button;
				button.SendEvent(pointerDown);
			}
		}

		private static void PointerUp(Button button)
		{
			Vector2 position = button.worldBound.center;
			Event mouseUp = new Event
			{
				type = EventType.MouseUp,
				mousePosition = position,
				button = 0,
				clickCount = 1
			};

			using (PointerUpEvent pointerUp = PointerUpEvent.GetPooled(mouseUp))
			{
				pointerUp.target = button;
				button.SendEvent(pointerUp);
			}
		}

		private static void Click(Button button)
		{
			PointerDown(button);
			PointerUp(button);
		}

		private static IEnumerator Open()
		{
			yield return SceneManager.LoadSceneAsync(ProbeScene, LoadSceneMode.Single);
			yield return null;

			ILocalizationService localization = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>()[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
		}

		[UnityTest]
		public IEnumerator SharedStyleProbe_UsesSharedClassesAcrossScreens()
		{
			yield return Open();

			VisualElement root = Root();
			VisualTreeAsset styleProbeAsset = Resources.Load<VisualTreeAsset>("UiStyleProbe");
			Assert.IsNotNull(styleProbeAsset, "The second test screen must be available as a resource");

			VisualElement styleProbe = styleProbeAsset.Instantiate();
			root.Add(styleProbe);
			yield return null;

			VisualElement mainPage = root.Q<VisualElement>("probe-root");
			VisualElement mainContent = root.Q<VisualElement>(className: "layout-content");
			VisualElement warning = root.Q<VisualElement>(UiProbeView.WarningContainerName);
			VisualElement list = root.Q<VisualElement>(UiProbeView.ListName);
			VisualElement stylePage = styleProbe.Q<VisualElement>("style-probe-page");
			VisualElement styleTitle = styleProbe.Q<VisualElement>("style-probe-title");
			VisualElement styleCard = styleProbe.Q<VisualElement>("style-probe-card");

			Assert.AreEqual(mainPage.resolvedStyle.backgroundColor, stylePage.resolvedStyle.backgroundColor);
			Assert.AreEqual(mainContent.resolvedStyle.paddingLeft, stylePage.resolvedStyle.paddingLeft);
			Assert.AreEqual(root.Q<Label>(UiProbeView.TitleName).resolvedStyle.fontSize, styleTitle.resolvedStyle.fontSize);
			Assert.AreEqual(root.Q<Label>(UiProbeView.TitleName).resolvedStyle.color, styleTitle.resolvedStyle.color);
			Assert.AreEqual(warning.resolvedStyle.paddingTop, styleCard.resolvedStyle.paddingTop);
			Assert.AreEqual(warning.resolvedStyle.flexDirection, styleCard.resolvedStyle.flexDirection);
			Assert.AreEqual(list.resolvedStyle.backgroundColor, styleCard.resolvedStyle.backgroundColor);
		}

		[UnityTest]
		public IEnumerator SharedButtons_ApplyVariantsFocusPressedAndTouchTarget()
		{
			yield return Open();

			VisualTreeAsset styleProbeAsset = Resources.Load<VisualTreeAsset>("UiStyleProbe");
			VisualElement styleProbe = styleProbeAsset.Instantiate();
			Root().Add(styleProbe);
			yield return null;

			Button primary = styleProbe.Q<Button>("style-probe-primary");
			Button secondary = styleProbe.Q<Button>("style-probe-secondary");
			Button destructive = styleProbe.Q<Button>("style-probe-destructive");
			Button busy = styleProbe.Q<Button>("style-probe-busy");
			primary.text = "Primary";
			secondary.text = "Secondary";
			destructive.text = "Destructive";
			busy.text = "Busy";

			Assert.AreEqual(48f, primary.resolvedStyle.minHeight.value);
			Assert.AreEqual(new Color(243f / 255f, 189f / 255f, 118f / 255f), primary.resolvedStyle.backgroundColor);
			Assert.AreEqual(new Color(43f / 255f, 56f / 255f, 100f / 255f), secondary.resolvedStyle.backgroundColor);
			Assert.AreEqual(new Color(240f / 255f, 164f / 255f, 154f / 255f), destructive.resolvedStyle.color);

			primary.Focus();
			yield return null;

			Assert.AreEqual(new Color(168f / 255f, 200f / 255f, 245f / 255f), primary.resolvedStyle.borderTopColor);
			PointerDown(primary);
			yield return null;

			Assert.AreEqual(new Color(43f / 255f, 56f / 255f, 100f / 255f), primary.resolvedStyle.backgroundColor);
			PointerUp(primary);
			busy.SetEnabled(false);
			busy.AddToClassList("button-busy");
			yield return null;

			Assert.AreEqual(new Color(243f / 255f, 189f / 255f, 118f / 255f), busy.resolvedStyle.borderTopColor);
		}

		[UnityTest]
		public IEnumerator Probe_Opened_DisplaysLocalizedWarningWithIcon()
		{
			yield return Open();

			VisualElement root = Root();
			Label icon = root.Q<Label>(UiProbeView.WarningIconName);
			Label message = root.Q<Label>(UiProbeView.WarningMessageName);

			Assert.IsNotNull(icon, "Warnings must include a visible icon");
			Assert.IsNotNull(message, "Warnings must include localized text");
			Assert.AreEqual("!", icon.text);
			Assert.AreEqual("Could not save progress. Try again.", message.text);
			Assert.AreEqual(WhiteSpace.Normal, message.resolvedStyle.whiteSpace);
			Assert.Greater(message.worldBound.width, 0f);
			Assert.Greater(icon.worldBound.width, 0f);
			Assert.AreEqual(242f / 255f, icon.resolvedStyle.color.r, 0.01f);
		}

		[UnityTest]
		public IEnumerator WarningMessage_ConstrainedWidth_WrapsWithinContainer()
		{
			yield return Open();

			VisualElement root = Root();
			VisualElement warning = root.Q<VisualElement>(UiProbeView.WarningContainerName);
			Label icon = root.Q<Label>(UiProbeView.WarningIconName);
			Label message = root.Q<Label>(UiProbeView.WarningMessageName);
			warning.style.width = 180f;
			message.style.width = 90f;
			message.style.flexGrow = 0f;

			yield return null;

			Assert.Greater(message.worldBound.height, icon.worldBound.height);
			Assert.LessOrEqual(message.worldBound.xMax, warning.worldBound.xMax);
		}

		[UnityTest]
		public IEnumerator ProbeView_WhenWarningIconIsMissing_RefusesConstruction()
		{
			yield return Open();

			VisualElement root = Root();
			ILocalizationService localization = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>()[0].Container.Resolve<ILocalizationService>();
			root.Q<Label>(UiProbeView.WarningIconName).RemoveFromHierarchy();

			Assert.Throws<InvalidOperationException>(() => new UiProbeView(root, localization));
		}

		[UnityTest]
		public IEnumerator Probe_Opened_LaysOutWithCyrillicCapableFontAndScrollableList()
		{
			yield return Open();

			VisualElement root = Root();

			Assert.Greater(root.resolvedStyle.width, 0f, "The panel must have a layout");
			Assert.IsNotNull(root.Q<Label>(UiProbeView.TitleName).resolvedStyle.unityFontDefinition.fontAsset, "The Noto font asset must be applied");

			ListView list = root.Q<ListView>(UiProbeView.ListName);

			Assert.Greater(list.worldBound.height, 0f);
			Assert.IsNotNull(list.Q<ScrollView>(), "The list must be scrollable");
		}

		[UnityTest]
		public IEnumerator TapButton_SubmittedAndClicked_CountsOneActivationEach()
		{
			yield return Open();

			VisualElement root = Root();
			Button button = root.Q<Button>(UiProbeView.TapButtonName);
			Submit(button);
			Assert.AreEqual("Presses: 1", root.Q<Label>(UiProbeView.TapsName).text);

			Click(button);

			Assert.AreEqual("Presses: 2", root.Q<Label>(UiProbeView.TapsName).text);
		}

		[UnityTest]
		public IEnumerator DisabledAndBusyButtons_SubmitAndClick_DoNotInvokeHandler()
		{
			yield return Open();

			VisualTreeAsset styleProbeAsset = Resources.Load<VisualTreeAsset>("UiStyleProbe");
			VisualElement styleProbe = styleProbeAsset.Instantiate();
			Root().Add(styleProbe);
			yield return null;

			Button disabled = styleProbe.Q<Button>("style-probe-disabled");
			Button busy = styleProbe.Q<Button>("style-probe-busy");
			int invocationCount = 0;
			disabled.clicked += () => invocationCount++;
			busy.clicked += () => invocationCount++;
			disabled.SetEnabled(false);
			busy.SetEnabled(false);
			busy.AddToClassList("button-busy");

			Submit(disabled);
			Click(disabled);
			Submit(busy);
			Click(busy);

			Assert.AreEqual(0, invocationCount, "Disabled and busy buttons must ignore submit and pointer input");
		}

		[UnityTest]
		public IEnumerator LanguageButton_Submitted_CyclesLocalesAndKeepsListRows()
		{
			yield return Open();

			VisualElement root = Root();
			Button language = root.Q<Button>(UiProbeView.LanguageButtonName);
			Submit(language);
			yield return null;

			Assert.AreEqual("Перевірка UI Toolkit", root.Q<Label>(UiProbeView.TitleName).text);
			Assert.AreEqual("Не вдалося зберегти прогрес. Спробуйте ще раз.", root.Q<Label>(UiProbeView.WarningMessageName).text);

			Submit(language);
			yield return null;

			Assert.AreEqual("Проверка UI Toolkit", root.Q<Label>(UiProbeView.TitleName).text);
			Assert.AreEqual("Не удалось сохранить прогресс. Попробуйте ещё раз.", root.Q<Label>(UiProbeView.WarningMessageName).text);
			Assert.AreEqual(UiProbeView.RowCount, root.Q<ListView>(UiProbeView.ListName).itemsSource.Count);
		}

		[UnityTest]
		public IEnumerator Probe_Reloaded_DoesNotDuplicatePresses()
		{
			yield return Open();
			Submit(Root().Q<Button>(UiProbeView.TapButtonName));
			yield return Open();
			Submit(Root().Q<Button>(UiProbeView.TapButtonName));

			Assert.AreEqual("Presses: 1", Root().Q<Label>(UiProbeView.TapsName).text, "A reload must start a fresh screen with one subscription");
		}
	}
}
