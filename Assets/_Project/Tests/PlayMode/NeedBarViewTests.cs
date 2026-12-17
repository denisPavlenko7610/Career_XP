using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CareerXP.Tests
{
	public sealed class NeedBarViewTests
	{
		[UnityTest]
		public IEnumerator BoundaryValues_DisplayFractionAndGoodDirection()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
			VisualElement shell = root.Q<VisualElement>("session-shell");
			VisualElement host = new VisualElement();
			host.name = "need-bar-test-host";
			shell.Add(host);

			NeedBarView view = new NeedBarView(
				host,
				"satiety-test",
				"profile.satiety",
				NeedBarDirection.HigherIsBetter,
				localization);
			ProgressBar bar = root.Q<ProgressBar>("satiety-test" + NeedBarView.BarSuffix);
			Label value = root.Q<Label>("satiety-test" + NeedBarView.ValueSuffix);
			Label direction = root.Q<Label>("satiety-test" + NeedBarView.DirectionSuffix + NeedBarView.DirectionLabelSuffix);

			Assert.AreEqual("Value unavailable", root.Q<Label>("satiety-test" + NeedBarView.StatusSuffix + NeedBarView.StatusLabelSuffix).text);

			view.SetValue(0, 100);
			Assert.AreEqual("0/100", value.text);
			Assert.AreEqual(0f, bar.value);
			Assert.AreEqual("Satiety", bar.title);
			Assert.AreEqual("Higher is better", direction.text);
			Assert.IsTrue(root.Q<VisualElement>("satiety-test" + NeedBarView.StatusSuffix).ClassListContains("ui-status-indicator"));

			view.SetValue(100, 100);
			Assert.AreEqual("100/100", value.text);
			Assert.AreEqual(100f, bar.value);
			Assert.AreEqual("Value is within range", root.Q<Label>("satiety-test" + NeedBarView.StatusSuffix + NeedBarView.StatusLabelSuffix).text);

			host.RemoveFromHierarchy();
			yield return null;
		}

		[UnityTest]
		public IEnumerator InvalidValues_RemainVisibleAndOnlyProgressIsClamped()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
			VisualElement shell = root.Q<VisualElement>("session-shell");
			VisualElement host = new VisualElement();
			host.name = "need-bar-invalid-test-host";
			shell.Add(host);

			NeedBarView view = new NeedBarView(
				host,
				"invalid-need-test",
				"profile.energy",
				NeedBarDirection.HigherIsBetter,
				localization);
			ProgressBar bar = root.Q<ProgressBar>("invalid-need-test" + NeedBarView.BarSuffix);
			Label value = root.Q<Label>("invalid-need-test" + NeedBarView.ValueSuffix);
			VisualElement status = root.Q<VisualElement>("invalid-need-test" + NeedBarView.StatusSuffix);
			Label statusText = root.Q<Label>("invalid-need-test" + NeedBarView.StatusSuffix + NeedBarView.StatusLabelSuffix);

			view.SetValue(-5, 100);
			Assert.AreEqual("-5/100", value.text);
			Assert.AreEqual(0f, bar.value);
			Assert.AreEqual("Invalid value", statusText.text);
			Assert.IsTrue(status.Q<VisualElement>("invalid-need-test" + NeedBarView.StatusSuffix + NeedBarView.StatusIconSuffix).ClassListContains("ui-status-icon--warning"));

			view.SetValue(105, 100);
			Assert.AreEqual("105/100", value.text);
			Assert.AreEqual(100f, bar.value);

			view.SetValue(5, 0);
			Assert.AreEqual("5/0", value.text);
			Assert.AreEqual(0f, bar.value);
			Assert.AreEqual("Invalid value", statusText.text);

			host.RemoveFromHierarchy();
			yield return null;
		}

		[UnityTest]
		public IEnumerator LowerIsBetter_UsesLocalizedDirection()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("uk");

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
			VisualElement shell = root.Q<VisualElement>("session-shell");
			VisualElement host = new VisualElement();
			host.name = "need-bar-lower-test-host";
			shell.Add(host);

			NeedBarView view = new NeedBarView(
				host,
				"stress-test",
				"profile.energy",
				NeedBarDirection.LowerIsBetter,
				localization);
			view.SetValue(5, 10);

			string[] locales = { "en", "uk", "ru" };
			string[] labels = { "Energy", "Енергія", "Энергия" };
			string[] directions = { "Lower is better", "Чим нижче — тим краще", "Чем ниже — тем лучше" };
			string[] validStatuses =
			{
				"Value is within range",
				"Значення в межах діапазону",
				"Значение в допустимом диапазоне"
			};
			string[] invalidStatuses = { "Invalid value", "Некоректне значення", "Некорректное значение" };
			Label directionGlyph = root.Q<Label>("stress-test" + NeedBarView.DirectionSuffix + NeedBarView.DirectionGlyphSuffix);
			Label directionLabel = root.Q<Label>("stress-test" + NeedBarView.DirectionSuffix + NeedBarView.DirectionLabelSuffix);
			ProgressBar bar = root.Q<ProgressBar>("stress-test" + NeedBarView.BarSuffix);
			Label status = root.Q<Label>("stress-test" + NeedBarView.StatusSuffix + NeedBarView.StatusLabelSuffix);

			for (int index = 0; index < locales.Length; index++)
			{
				yield return localization.SetLocaleAsync(locales[index]);
				view.RefreshLocalizedText();

				Assert.AreEqual("↓", directionGlyph.text);
				Assert.AreEqual(directions[index], directionLabel.text);
				Assert.AreEqual(labels[index], bar.title);
				Assert.AreEqual(validStatuses[index], status.text);

				view.SetValue(-1, 10);
				Assert.AreEqual(invalidStatuses[index], status.text);
				view.SetValue(5, 10);
			}

			host.RemoveFromHierarchy();
			yield return null;
		}
	}
}