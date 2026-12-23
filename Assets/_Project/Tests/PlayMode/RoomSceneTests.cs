using System.Collections;
using System.Collections.Generic;
using System.IO;
using CareerXP.Bootstrap;
using CareerXP.Infrastructure.Content;
using CareerXP.Presentation;
using NUnit.Framework;
using RD.DependencyInjection;
using RD.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class RoomSceneTests
	{
		private const string MainScene = "Main";

		private SessionShellScreen _shell;
		private GameSession _session;
		private GameSessionProjectionQueryService _projectionQuery;
		private VisualElement _root;
		private ClassicCatalog _catalog;

		[UnityTest]
		public IEnumerator Room_ReplacesTabsOnlyWhileASessionExists()
		{
			yield return OpenMain();

			Assert.IsFalse(_shell.View.IsRoomVisible);

			yield return StartSession(15000, 80, 85);

			Assert.IsTrue(_shell.View.IsRoomVisible);
			Assert.AreEqual("$150", _root.Q<Label>(RoomView.MoneyName).text);
			Assert.AreEqual("80", _root.Q<Label>(RoomView.SatietyName + "-value").text);
			Assert.AreEqual("85", _root.Q<Label>(RoomView.EnergyName + "-value").text);
		}

		[UnityTest]
		public IEnumerator Room_FoodSheetSubmitsTheSelectedMealAndBackClosesIt()
		{
			yield return OpenMain();
			yield return StartSession(15000, 50, 85);

			Submit(RoomView.FoodButtonName);
			yield return null;
			Submit(RoomView.OptionPrefix + "classic.food.2");
			Submit(RoomView.SheetConfirmName);
			yield return null;
			yield return null;

			Assert.AreEqual(14800, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual("$148", _root.Q<Label>(RoomView.MoneyName).text);
			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back closes the open sheet first");
			Assert.IsFalse(_shell.View.TryNavigateBack(), "Back from the room leaves it to the menu");
		}

		[UnityTest]
		public IEnumerator Room_UnaffordableMealShowsTheReasonAndCannotBeConfirmed()
		{
			yield return OpenMain();
			yield return StartSession(100, 50, 85);

			Submit(RoomView.FoodButtonName);
			yield return null;
			Submit(RoomView.OptionPrefix + "classic.food.2");
			yield return null;

			Assert.AreEqual(
				"Not enough money",
				_root.Q<Label>(RoomView.OptionPrefix + "classic.food.2-reason").text);
			Assert.IsFalse(_root.Q<Button>(RoomView.SheetConfirmName).enabledSelf);
			Assert.AreEqual(100, _session.State.Character.Wallet.Balance.Cents);
		}

		[UnityTest]
		public IEnumerator Room_RecommendsWorkThenWhatBlocksIt()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection ready));
			RoomOptionKind readyKind = RoomOptionBuilder.GetRecommended(ready).Kind;
			Assert.IsTrue(readyKind == RoomOptionKind.Work || readyKind == RoomOptionKind.Gig);

			yield return StartSession(15000, 80, 0);

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection tired));
			Assert.AreEqual(RoomOptionKind.Rest, RoomOptionBuilder.GetRecommended(tired).Kind);

			yield return StartSession(0, 0, 85);

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection hungry));
			RoomOption meal = RoomOptionBuilder.GetRecommended(hungry);
			Assert.AreEqual(RoomOptionKind.Food, meal.Kind);
			Assert.AreEqual(0, meal.MoneyDeltaMinor, "A player without money must be offered free food");
		}

		[UnityTest]
		public IEnumerator Room_PrimaryButtonPerformsTheRecommendedJob()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Submit(RoomView.PrimaryButtonName);
			yield return null;
			yield return null;

			Assert.Greater(_session.State.Character.Wallet.Balance.Cents, 15000);
		}

		[UnityTest]
		[Timeout(300000)]
		public IEnumerator Room_PrimaryButtonAloneReachesJunior()
		{
			const int JuniorRank = 5;
			const int MaximumPresses = 160;

			yield return OpenMain();
			yield return StartSession(2000, 80, 85);

			int rank = 1;
			float startedAt = Time.realtimeSinceStartup;
			List<string> steps = new List<string>();

			while (rank < JuniorRank && steps.Count < MaximumPresses)
			{
				Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection before));
				string label = _root.Q<Button>(RoomView.PrimaryButtonName).text;

				Submit(RoomView.PrimaryButtonName);
				GameSessionProjection after = before;
				yield return WaitUntil(() =>
					_projectionQuery.TryGetProjection(out after)
					&& after.Revision > before.Revision
					&& _root.Q<Button>(RoomView.PrimaryButtonName).enabledSelf);

				Assert.Greater(after.Revision, before.Revision, "The main button did nothing: " + label);
				rank = after.CareerWork.CurrentRank.Rank;
				steps.Add(string.Format(
					"{0}. {1} | rank {2}, XP {3}, {4} cents, minute {5}, real {6:F1} s",
					steps.Count + 1,
					label,
					rank,
					after.CareerWork.CurrentXp,
					after.Bank.WalletBalance.Cents,
					_session.State.Clock.TotalMinutes,
					Time.realtimeSinceStartup - startedAt));
			}

			TestContext.WriteLine(string.Join("\n", steps));
			Assert.AreEqual(JuniorRank, rank, string.Join("\n", steps));
		}

		[UnityTest]
		public IEnumerator Room_CityOpensBuildingsAndBackReturnsToTheRoom()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Submit(RoomView.CityButtonName);
			Submit(RoomView.HouseButtonName);
			yield return null;

			Assert.IsTrue(_shell.View.IsRoomVisible);
			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back closes the building");
			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back leaves the city");
			Assert.IsFalse(_shell.View.TryNavigateBack(), "Back from the room leaves it to the menu");

			Submit(RoomView.CityButtonName);
			Submit(RoomView.HouseButtonName);
			Submit(RoomView.MoreButtonName);
			yield return null;
			yield return null;

			Assert.IsFalse(_shell.View.IsRoomVisible);
			Assert.AreEqual("classic.finance", _shell.View.CurrentTabId);

			Submit(SessionShellView.RoomButtonName);
			yield return null;

			Assert.IsTrue(_shell.View.IsRoomVisible);
		}

		[UnityTest]
		public IEnumerator Room_BankDepositsAndWithdrawsEverything()
		{
			yield return OpenMain();
			yield return StartSession(10000, 80, 85);

			Submit(RoomView.CityButtonName);
			Submit(RoomView.BankButtonName);
			Submit(RoomView.OptionPrefix + "classic.bank.put_small");
			Submit(RoomView.SheetConfirmName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents == 0);

			Assert.AreEqual(0, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual(10000, _session.State.Bank.DepositBalance.Cents);

			yield return null;
			Submit(RoomView.OptionPrefix + "classic.bank.take_all");
			Submit(RoomView.SheetConfirmName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents == 10000);

			Assert.AreEqual(10000, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual(0, _session.State.Bank.DepositBalance.Cents);
		}

		[UnityTest]
		public IEnumerator Room_BankRefusesMoreThanTheWalletHolds()
		{
			yield return OpenMain();
			yield return StartSession(9999, 80, 85);

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			IReadOnlyList<RoomOption> options = RoomOptionBuilder.GetBank(projection);

			Assert.IsFalse(options[0].IsAvailable);
			Assert.IsFalse(options[1].IsAvailable);
			Assert.IsTrue(options[2].IsAvailable);
			Assert.IsFalse(options[3].IsAvailable);
		}

		[UnityTest]
		public IEnumerator Room_GarageSellsOnlyAfterConfirmation()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			RoomOption transport = RoomOptionBuilder.GetTransport(projection)[0];
			Assert.IsTrue(transport.IsAvailable);

			Submit(RoomView.CityButtonName);
			Submit(RoomView.GarageButtonName);
			Submit(RoomView.SheetConfirmName);
			yield return null;
			Submit(PropertyPanelView.CancelButtonName);
			yield return null;

			Assert.AreEqual(15000, _session.State.Character.Wallet.Balance.Cents);

			Submit(RoomView.SheetConfirmName);
			yield return null;
			Submit(PropertyPanelView.ConfirmButtonName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 15000);

			Assert.AreEqual(15000 + transport.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);

			yield return null;
			Assert.IsNotNull(_root.Q<Button>(RoomView.OptionName(transport.Id) + "-sell"));
		}

		[UnityTest]
		public IEnumerator Room_ShopKeepsBusinessesLockedForABeginner()
		{
			yield return OpenMain();
			yield return StartSession(10000000, 80, 85);

			Submit(RoomView.CityButtonName);
			Submit(RoomView.ShopButtonName);
			yield return null;

			Assert.IsFalse(_root.Q<Button>(RoomView.SheetConfirmName).enabledSelf);
		}

		[UnityTest]
		public IEnumerator Room_StudyTabBuysACourseThenStudiesIt()
		{
			yield return OpenMain();
			yield return StartSession(500000, 80, 85);

			Submit(RoomView.WorkButtonName);
			Submit(RoomView.StudyTabName);
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection before));
			RoomOption offer = RoomOptionBuilder.GetStudy(before)[0];
			Assert.AreEqual(RoomOptionKind.CourseBuy, offer.Kind);

			Submit(RoomView.OptionName(offer.Id));
			Submit(RoomView.SheetConfirmName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 500000);

			Assert.AreEqual(500000 + offer.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);
			long minuteBeforeStudy = _session.State.Clock.TotalMinutes;

			yield return WaitUntil(() => _root.Q<Button>(RoomView.SheetConfirmName).enabledSelf);
			Submit(RoomView.OptionName(offer.Id));
			Submit(RoomView.SheetConfirmName);
			yield return WaitUntil(() => _session.State.Clock.TotalMinutes > minuteBeforeStudy);

			Assert.Greater(_session.State.Clock.TotalMinutes, minuteBeforeStudy);
		}

		[UnityTest]
		public IEnumerator Room_PcAndProgramTabsBuyAndRefuse()
		{
			yield return OpenMain();
			yield return StartSession(10000, 80, 85);

			Submit(RoomView.WorkButtonName);
			Submit(RoomView.PcTabName);
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			RoomOption upgrade = RoomOptionBuilder.GetParts(projection)[0];
			Assert.IsTrue(upgrade.IsAvailable);
			Assert.Greater(upgrade.RatingAfter, upgrade.RatingBefore);

			Submit(RoomView.OptionName(upgrade.Id));
			Submit(RoomView.SheetConfirmName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 10000);

			Assert.AreEqual(10000 + upgrade.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);

			yield return StartSession(0, 80, 85);
			Submit(RoomView.WorkButtonName);
			Submit(RoomView.SoftwareTabName);
			yield return null;

			Assert.IsFalse(_root.Q<Button>(RoomView.SheetConfirmName).enabledSelf);
			Assert.IsNotNull(_root.Q<Button>(RoomView.MoreButtonName));

			Submit(RoomView.MoreButtonName);
			yield return null;
			yield return null;

			Assert.IsFalse(_shell.View.IsRoomVisible);
			Assert.AreEqual("classic.software", _shell.View.CurrentTabId);
		}

		private static IEnumerator WaitUntil(System.Func<bool> condition)
		{
			for (int frame = 0; frame < 120 && !condition(); frame++)
			{
				yield return null;
			}
		}

		[UnityTest]
		public IEnumerator LocaleSwitch_TranslatesEveryVisibleTextAndKeepsIdsAndSession()
		{
			yield return OpenMain();
			yield return StartSession(5000000, 60, 70);

			ILocalizationService localization = Object.FindObjectsByType<SessionLifetimeScope>()[0].Container.Resolve<ILocalizationService>();
			List<string> issues = new List<string>();
			System.Action<LocalizationIssue> onIssue = issue => issues.Add(issue.Locale + " " + issue.Key);
			localization.IssueDetected += onIssue;

			string[][] paths =
			{
				new string[0],
				new[] { RoomView.WorkButtonName, RoomView.WorkTabName },
				new[] { RoomView.WorkButtonName, RoomView.StudyTabName },
				new[] { RoomView.WorkButtonName, RoomView.PcTabName },
				new[] { RoomView.WorkButtonName, RoomView.SoftwareTabName },
				new[] { RoomView.FoodButtonName },
				new[] { RoomView.RestButtonName },
				new[] { RoomView.CityButtonName, RoomView.BankButtonName },
				new[] { RoomView.CityButtonName, RoomView.HouseButtonName },
				new[] { RoomView.CityButtonName, RoomView.ShopButtonName },
				new[] { RoomView.CityButtonName, RoomView.GarageButtonName }
			};

			long money = _session.State.Character.Wallet.Balance.Cents;
			long minutes = _session.State.Clock.TotalMinutes;

			try
			{
				foreach (string[] path in paths)
				{
					foreach (string button in path)
					{
						Submit(button);
						yield return null;
					}

					yield return localization.SetLocaleAsync("en");
					yield return null;
					List<string> ids = CollectIds();

					foreach (string locale in new[] { "uk", "ru", "en" })
					{
						string previous = localization.CurrentLocale;
						yield return localization.SetLocaleAsync(locale);
						yield return null;

						List<string> missingIds = new List<string>(ids);
						CollectIds().ForEach(id => missingIds.Remove(id));
						CollectionAssert.IsEmpty(missingIds, string.Join(" > ", path) + " lost element ids in " + locale);
						CollectionAssert.IsEmpty(CollectStaleTexts(previous, locale), string.Join(" > ", path) + " " + previous + " to " + locale);
					}

					while (_shell.View.TryNavigateBack())
					{
						yield return null;
					}
				}

				CollectionAssert.IsEmpty(issues);
				Assert.AreEqual(money, _session.State.Character.Wallet.Balance.Cents);
				Assert.AreEqual(minutes, _session.State.Clock.TotalMinutes);
			}
			finally
			{
				localization.IssueDetected -= onIssue;
				_ = localization.SetLocaleAsync("en");
			}
		}

		[Test]
		public void RoomScene_GrowsAtInternAndSenior()
		{
			Assert.AreEqual(0, RoomSceneView.GetStage(-1));
			Assert.AreEqual(0, RoomSceneView.GetStage(2));
			Assert.AreEqual(1, RoomSceneView.GetStage(3));
			Assert.AreEqual(1, RoomSceneView.GetStage(5));
			Assert.AreEqual(2, RoomSceneView.GetStage(6));
			Assert.AreEqual(2, RoomSceneView.GetStage(9));
		}

		[Test]
		public void RoomScene_PicksTheSkyFromTheGameHour()
		{
			Assert.AreEqual("night", RoomSceneView.GetPhase(5));
			Assert.AreEqual("day", RoomSceneView.GetPhase(6));
			Assert.AreEqual("evening", RoomSceneView.GetPhase(17));
			Assert.AreEqual("night", RoomSceneView.GetPhase(21));
		}

		private IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");

			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			for (int attempt = 0; attempt < 120 && !catalogProvider.IsLoaded; attempt++)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing the room");
			_catalog = catalogProvider.Catalog;
			_session = scope.Container.Resolve<GameSession>();
			_projectionQuery = scope.Container.Resolve<GameSessionProjectionQueryService>();
			_shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			_root = _shell.GetComponent<UIDocument>().rootVisualElement;
		}

		private IEnumerator StartSession(long moneyMinor, int satiety, int energy)
		{
			PcPresetDefinition preset = _catalog.Presets.Get(ContentId.Create("classic.preset.1"));
			PcEquipmentState equipment = new PcEquipmentState(_catalog.Equipment.All);

			foreach (ContentId itemId in preset.EquipmentIds)
			{
				Assert.IsTrue(equipment.TryAddOwnedItem(_catalog.Equipment.Get(itemId)));
			}

			Assert.AreEqual(PcEquipmentPresetResult.Applied, equipment.ApplyPreset(preset));

			GameState state = GameState.StartNew(
				new StartingConfig(moneyMinor, 0, 0, satiety, energy, 480),
				new NeedsConfig(3),
				new GameCalendar(30),
				17,
				equipment,
				new SoftwareState(_catalog.Software),
				new CourseState(_catalog.Courses));
			_session.ReplaceState(new GameSessionState(state, 17, 1));
			_shell.Menu.Hide();
			yield return null;
		}

		private List<string> CollectIds()
		{
			List<string> ids = new List<string>();
			_root.Query<VisualElement>().ForEach(element =>
			{
				if (!string.IsNullOrEmpty(element.name))
				{
					ids.Add(element.name);
				}
			});

			return ids;
		}

		private List<string> CollectStaleTexts(string previousLocale, string locale)
		{
			HashSet<string> previousTexts = LoadTexts(previousLocale);
			previousTexts.ExceptWith(LoadTexts(locale));
			List<string> stale = new List<string>();
			_root.Query<TextElement>().ForEach(element =>
			{
				if (element.resolvedStyle.display != DisplayStyle.None && previousTexts.Contains(element.text))
				{
					stale.Add(element.name + "=" + element.text);
				}
			});

			return stale;
		}

		private static HashSet<string> LoadTexts(string locale)
		{
			string projectRoot = Path.Combine(UnityEngine.Application.dataPath, "_Project");
			string[] paths =
			{
				Path.Combine(projectRoot, "Localization", "UIStrings.csv"),
				Path.Combine(projectRoot, "Content", "GameData", "Localization", "Strings.csv")
			};
			HashSet<string> texts = new HashSet<string>();

			foreach (string path in paths)
			{
				foreach (CatalogRow row in CatalogTable.Parse(Path.GetFileName(path), File.ReadAllText(path), "key", "en", "uk", "ru").Rows)
				{
					texts.Add(row.GetString(locale));
				}
			}

			return texts;
		}

		private void Submit(string buttonName)
		{
			Button button = _root.Q<Button>(buttonName);
			Assert.IsNotNull(button, buttonName);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}
	}
}
