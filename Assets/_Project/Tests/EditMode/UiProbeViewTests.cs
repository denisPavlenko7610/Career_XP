using System;
using System.IO;
using CareerXP.Infrastructure.Localization;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class UiProbeViewTests
	{
		private const string UxmlPath = "Assets/_Project/UI/Screens/UiProbe.uxml";

		private sealed class FakeLocalization : ILocalizationService
		{
			private Action<RD.Localization.LocaleChanged> _changed;
			private int _subscribers;

			public string Prefix = string.Empty;

			public int Subscribers
			{
				get { return _subscribers; }
			}

			public string CurrentLocale
			{
				get { return "en"; }
			}

			public System.Collections.Generic.IReadOnlyCollection<string> AvailableLocales
			{
				get { return new[] { "en" }; }
			}

			public bool IsChangingLocale
			{
				get { return false; }
			}

			public event Action<RD.Localization.LocaleChanged> LocaleChanged
			{
				add
				{
					_changed += value;
					_subscribers++;
				}
				remove
				{
					_changed -= value;
					_subscribers--;
				}
			}

			public event Action<LocalizationIssue> IssueDetected
			{
				add { }
				remove { }
			}

			public void Raise()
			{
				_changed?.Invoke(new RD.Localization.LocaleChanged("en", "uk"));
			}

			public string Get(string key)
			{
				return Prefix + key;
			}

			public string Get(string key, params object[] arguments)
			{
				return Prefix + key;
			}

			public bool TryGet(string key, out string text)
			{
				text = Prefix + key;

				return true;
			}

			public bool TryGet(string key, out string text, params object[] arguments)
			{
				text = Prefix + key;

				return true;
			}

			public Awaitable SetLocaleAsync(string locale, System.Threading.CancellationToken cancellationToken = default)
			{
				return RD.Foundation.AwaitableExtensions.Completed;
			}

			public void Dispose()
			{
			}
		}

		private static ILocalizationService CreateLocalization()
		{
			string csv = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "_Project", "Localization", "UIStrings.csv"));

			return new LocalizationService(new CsvLocalizationProvider(csv));
		}

		private static VisualElement CreateRoot()
		{
			VisualTreeAsset asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);

			Assert.IsNotNull(asset, "Missing " + UxmlPath);

			VisualElement root = new VisualElement();
			asset.CloneTree(root);

			return root;
		}

		[Test]
		public void Constructor_RealUxml_FillsTextFromLocalization()
		{
			VisualElement root = CreateRoot();

			using (new UiProbeView(root, CreateLocalization()))
			{
				Assert.AreEqual("UI Toolkit check", root.Q<Label>(UiProbeView.TitleName).text);
				Assert.AreEqual("Tap or click", root.Q<Button>(UiProbeView.TapButtonName).text);
				Assert.AreEqual("Presses: 0", root.Q<Label>(UiProbeView.TapsName).text);
			}
		}

		[Test]
		public void ShowSaveStatus_FailureUsesLocalizedWarningAndSuccessHidesIt()
		{
			VisualElement root = CreateRoot();
			VisualElement warning = root.Q<VisualElement>(UiProbeView.WarningContainerName);

			using (UiProbeView view = new UiProbeView(root, CreateLocalization()))
			{
				view.ShowSaveStatus(SaveStatus.QuotaExceeded);

				Assert.AreEqual("Browser storage is full. Previous save is safe.", root.Q<Label>(UiProbeView.WarningMessageName).text);
				Assert.AreEqual(DisplayStyle.Flex, warning.style.display.value);

				view.ShowSaveStatus(SaveStatus.Unavailable);

				Assert.AreEqual("Browser storage is unavailable. Progress may not persist.", root.Q<Label>(UiProbeView.WarningMessageName).text);

				view.ShowSaveStatus(SaveStatus.Succeeded);

				Assert.AreEqual(DisplayStyle.None, warning.style.display.value);
			}
		}

		[Test]
		public void Constructor_RealUxml_ListHoldsEnoughRowsToScroll()
		{
			VisualElement root = CreateRoot();

			using (new UiProbeView(root, CreateLocalization()))
			{
				Assert.AreEqual(UiProbeView.RowCount, root.Q<ListView>(UiProbeView.ListName).itemsSource.Count);
				Assert.GreaterOrEqual(UiProbeView.RowCount, 50);
			}
		}

		[Test]
		public void Tap_Repeated_CountsEachPress()
		{
			VisualElement root = CreateRoot();

			using (UiProbeView view = new UiProbeView(root, CreateLocalization()))
			{
				view.Tap();
				view.Tap();

				Assert.AreEqual(2, view.TapCount);
				Assert.AreEqual("Presses: 2", root.Q<Label>(UiProbeView.TapsName).text);
			}
		}

		[Test]
		public void Constructor_MissingElement_IsRefusedWithName()
		{
			VisualElement root = new VisualElement();

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => new UiProbeView(root, CreateLocalization()));

			StringAssert.Contains(UiProbeView.TitleName, error.Message);
		}

		[Test]
		public void Constructor_NullArguments_AreRefused()
		{
			Assert.Throws<ArgumentNullException>(() => new UiProbeView(null, CreateLocalization()));
			Assert.Throws<ArgumentNullException>(() => new UiProbeView(CreateRoot(), null));
		}

		[Test]
		public void Dispose_Called_UnsubscribesFromLocaleChanges()
		{
			FakeLocalization localization = new FakeLocalization();
			UiProbeView view = new UiProbeView(CreateRoot(), localization);

			Assert.AreEqual(1, localization.Subscribers, "The view must subscribe once");

			view.Dispose();

			Assert.AreEqual(0, localization.Subscribers, "Dispose must release the subscription");
		}

		[Test]
		public void LocaleChanged_Raised_RefreshesVisibleText()
		{
			FakeLocalization localization = new FakeLocalization();
			VisualElement root = CreateRoot();

			using (new UiProbeView(root, localization))
			{
				localization.Prefix = "uk:";
				localization.Raise();

				Assert.AreEqual("uk:probe.title", root.Q<Label>(UiProbeView.TitleName).text);
			}
		}
	}
}
