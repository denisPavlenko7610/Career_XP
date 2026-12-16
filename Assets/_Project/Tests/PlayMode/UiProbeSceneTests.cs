using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;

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

		private static IEnumerator Open()
		{
			yield return SceneManager.LoadSceneAsync(ProbeScene, LoadSceneMode.Single);
			yield return null;

			ILocalizationService localization = UnityEngine.Object.FindObjectsByType<SessionLifetimeScope>()[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");
			yield return null;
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
		public IEnumerator TapButton_Submitted_CountsPress()
		{
			yield return Open();

			VisualElement root = Root();
			Submit(root.Q<Button>(UiProbeView.TapButtonName));
			Submit(root.Q<Button>(UiProbeView.TapButtonName));

			Assert.AreEqual("Presses: 2", root.Q<Label>(UiProbeView.TapsName).text);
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

			Submit(language);
			yield return null;

			Assert.AreEqual("Проверка UI Toolkit", root.Q<Label>(UiProbeView.TitleName).text);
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
