using System.Collections;
using CareerXP.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CareerXP.Tests
{
	public sealed class UiIconCatalogTests
	{
		[UnityTest]
		public IEnumerator RegisteredIcon_UsesTextureAndStandardSize()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			UIDocument document = screen.GetComponent<UIDocument>();
			VisualElement host = document.rootVisualElement.Q<VisualElement>("session-shell");
			Texture2D texture = new Texture2D(4, 4);
			UiIconCatalog catalog = ScriptableObject.CreateInstance<UiIconCatalog>();
			catalog.ReplaceEntries(new UiIconDefinition[]
			{
				new UiIconDefinition("learning", texture, "▤")
			});

			VisualElement icon = catalog.CreateIcon(host, "test-learning-icon", "learning");
			yield return null;

			Image image = icon.Q<Image>("test-learning-icon-image");
			Assert.IsNotNull(image);
			Assert.AreSame(texture, image.image);
			Assert.IsTrue(icon.ClassListContains("ui-icon"));
			Assert.IsTrue(image.ClassListContains("ui-icon-image"));
			Assert.That(icon.resolvedStyle.width, Is.EqualTo(24f).Within(1f));
			Assert.That(icon.resolvedStyle.height, Is.EqualTo(24f).Within(1f));

			icon.RemoveFromHierarchy();
			Object.Destroy(texture);
			Object.Destroy(catalog);
			yield return null;
		}

		[UnityTest]
		public IEnumerator MissingTexture_UsesEntryFallbackAndLogsWarning()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			UIDocument document = screen.GetComponent<UIDocument>();
			VisualElement host = document.rootVisualElement.Q<VisualElement>("session-shell");
			UiIconCatalog catalog = ScriptableObject.CreateInstance<UiIconCatalog>();
			catalog.ReplaceEntries(new UiIconDefinition[]
			{
				new UiIconDefinition("learning", null, "▤")
			});
			VisualElement card = SharedUiComponents.CreateCard(host, "missing-icon-card");
			Label existingContent = new Label("Existing card content");
			existingContent.name = "existing-card-content";
			card.Add(existingContent);

			LogAssert.Expect(LogType.Warning, "UI icon 'learning' has no texture asset; using fallback glyph.");
			VisualElement icon = catalog.CreateIcon(card, "missing-texture-icon", "learning");
			Label fallback = icon.Q<Label>("missing-texture-icon-fallback");

			Assert.IsNotNull(fallback);
			Assert.AreEqual("▤", fallback.text);
			Assert.IsTrue(fallback.ClassListContains("ui-icon-fallback"));
			Assert.AreSame(card, icon.parent);
			Assert.AreSame(existingContent, card.Q<Label>("existing-card-content"));

			Object.Destroy(catalog);
			yield return null;
		}

		[UnityTest]
		public IEnumerator UnknownIcon_UsesGenericFallbackAndLogsWarning()
		{
			yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
			yield return null;

			SessionShellScreen screen = Object.FindObjectsByType<SessionShellScreen>()[0];
			UIDocument document = screen.GetComponent<UIDocument>();
			VisualElement host = document.rootVisualElement.Q<VisualElement>("session-shell");
			UiIconCatalog catalog = ScriptableObject.CreateInstance<UiIconCatalog>();

			LogAssert.Expect(LogType.Warning, "UI icon 'unregistered' is not registered; using fallback glyph.");
			VisualElement icon = catalog.CreateIcon(host, "unknown-icon", "unregistered");
			Label fallback = icon.Q<Label>("unknown-icon-fallback");

			Assert.IsNotNull(fallback);
			Assert.AreEqual("?", fallback.text);
			Assert.IsTrue(icon.ClassListContains("ui-icon"));

			Object.Destroy(catalog);
			yield return null;
		}

		[Test]
		public void DuplicateIds_RejectCatalogWithoutReplacingCurrentEntries()
		{
			UiIconCatalog catalog = ScriptableObject.CreateInstance<UiIconCatalog>();
			catalog.ReplaceEntries(new UiIconDefinition[]
			{
				new UiIconDefinition("learning", null, "▤")
			});

			Assert.Throws<System.InvalidOperationException>(() => catalog.ReplaceEntries(new UiIconDefinition[]
			{
				new UiIconDefinition("duplicate", null, "A"),
				new UiIconDefinition("duplicate", null, "B")
			}));

			LogAssert.Expect(LogType.Warning, "UI icon 'learning' has no texture asset; using fallback glyph.");
			Assert.DoesNotThrow(() => catalog.CreateIcon(new VisualElement(), "retained-icon", "learning"));
			Object.Destroy(catalog);
		}

		[Test]
		public void InvalidArguments_AreRejected()
		{
			UiIconCatalog catalog = ScriptableObject.CreateInstance<UiIconCatalog>();
			VisualElement parent = new VisualElement();

			Assert.Throws<System.ArgumentNullException>(() => catalog.CreateIcon(null, "icon", "learning"));
			Assert.Throws<System.ArgumentException>(() => catalog.CreateIcon(parent, " ", "learning"));
			Assert.Throws<System.ArgumentException>(() => catalog.CreateIcon(parent, "icon", " "));
			Assert.Throws<System.ArgumentException>(() => new UiIconDefinition(" ", null, "?"));
			Assert.Throws<System.ArgumentException>(() => new UiIconDefinition("learning", null, " "));

			Object.Destroy(catalog);
		}
	}
}