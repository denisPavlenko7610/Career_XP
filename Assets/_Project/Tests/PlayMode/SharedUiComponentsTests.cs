using System;
using System.Collections;
using CareerXP.Bootstrap;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CareerXP.Tests
{
	public sealed class SharedUiComponentsTests
	{
		[UnityTest]
		public IEnumerator LongLocalizedTextAndLargeValues_WrapWithoutClipping()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope[] scopes = Object.FindObjectsByType<SessionLifetimeScope>();
			Assert.AreEqual(1, scopes.Length, "Main scene must hold exactly one session scope");
			ILocalizationService localization = scopes[0].Container.Resolve<ILocalizationService>();
			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;

			string[] locales = { "en", "uk", "ru" };
			string[] headings =
			{
				"Career status and progress information displayed without truncation",
				"Поточний кар’єрний статус і прогрес мають переноситися без обрізання",
				"Текущий карьерный статус и прогресс должны переноситься без обрезания"
			};
			string[] labels =
			{
				"Total available balance after confirmed transactions",
				"Загальний доступний баланс після підтверджених операцій",
				"Общий доступный баланс после подтверждённых операций"
			};
			string[] values =
			{
				"9,876,543,210,987,654.32",
				"9 876 543 210 987 654,32",
				"9 876 543 210 987 654,32"
			};
			string[] descriptions =
			{
				"Warning: this status message must remain visible and wrap without clipping",
				"Попередження: це повідомлення має залишатися видимим і переноситися без обрізання",
				"Предупреждение: это сообщение должно оставаться видимым и переноситься без обрезания"
			};

			for (int index = 0; index < locales.Length; index++)
			{
				yield return localization.SetLocaleAsync(locales[index]);

				VisualElement host = new VisualElement();
				host.name = "shared-ui-test-host";
				host.style.width = 260;
				host.style.flexDirection = FlexDirection.Column;
				root.Add(host);

				VisualElement card = SharedUiComponents.CreateCard(host, "shared-ui-test-card");
				VisualElement section = SharedUiComponents.CreateSection(card, "shared-ui-test-section", headings[index]);
				VisualElement sectionContent = section.Q<VisualElement>("shared-ui-test-section-content");
				VisualElement tile = SharedUiComponents.CreateStatTile(
					sectionContent,
					"shared-ui-test-tile",
					labels[index],
					string.Empty);
				SharedUiComponents.SetStatTileValue(tile, values[index]);
				VisualElement separator = SharedUiComponents.CreateSeparator(card, "shared-ui-test-separator");
				VisualElement icon = SharedUiComponents.CreateStatusIcon(
					card,
					"shared-ui-test-status",
					UiStatusKind.Warning,
					descriptions[index]);

				yield return null;
				yield return null;

				Label titleLabel = section.Q<Label>("shared-ui-test-section-title");
				Label statLabel = tile.Q<Label>("shared-ui-test-tile-label");
				Label statValue = tile.Q<Label>("shared-ui-test-tile-value");
				VisualElement statusBadge = icon.Q<VisualElement>("shared-ui-test-status-icon");
				Label statusGlyph = statusBadge.Q<Label>("shared-ui-test-status-glyph");
				Label statusMessage = icon.Q<Label>("shared-ui-test-status-label");
				Assert.AreEqual(headings[index], titleLabel.text);
				Assert.AreEqual(labels[index], statLabel.text);
				Assert.AreEqual(values[index], statValue.text);
				Assert.AreEqual(WhiteSpace.Normal, titleLabel.resolvedStyle.whiteSpace);
				Assert.AreEqual(WhiteSpace.Normal, statLabel.resolvedStyle.whiteSpace);
				Assert.AreEqual(WhiteSpace.Normal, statValue.resolvedStyle.whiteSpace);
				Assert.AreEqual(WhiteSpace.Normal, statusMessage.resolvedStyle.whiteSpace);
				Assert.Greater(titleLabel.layout.height, titleLabel.resolvedStyle.fontSize, "Long localized headings must wrap");
				Assert.Greater(statLabel.layout.height, statLabel.resolvedStyle.fontSize, "Long localized labels must wrap");
				Assert.Greater(statValue.layout.height, statValue.resolvedStyle.fontSize, "Large localized values must wrap");
				Assert.Greater(statusMessage.layout.height, statusMessage.resolvedStyle.fontSize, "Long localized status text must wrap");
				Assert.LessOrEqual(titleLabel.worldBound.xMax, card.worldBound.xMax + 1f);
				Assert.LessOrEqual(statValue.worldBound.xMax, card.worldBound.xMax + 1f);
				Assert.AreEqual("!", statusGlyph.text);
				Assert.AreEqual(descriptions[index], icon.tooltip);
				Assert.AreEqual(descriptions[index], statusMessage.text);
				Assert.IsTrue(card.ClassListContains("ui-card"));
				Assert.IsTrue(tile.ClassListContains("ui-stat-tile"));
				Assert.IsTrue(section.ClassListContains("ui-section"));
				Assert.IsTrue(separator.ClassListContains("ui-separator"));
				Assert.IsTrue(statusBadge.ClassListContains("ui-status-icon--warning"));

				host.RemoveFromHierarchy();
			}
		}

		[Test]
		public void CreateCard_WithNullParent_ThrowsArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => SharedUiComponents.CreateCard(null, "test-card"));
		}

		[Test]
		public void CreateStatusIcon_WithUnknownStatus_ThrowsArgumentOutOfRangeException()
		{
			VisualElement parent = new VisualElement();

			Assert.Throws<ArgumentOutOfRangeException>(
				() => SharedUiComponents.CreateStatusIcon(parent, "test-status", (UiStatusKind)int.MaxValue, "Warning"));
		}
	}
}