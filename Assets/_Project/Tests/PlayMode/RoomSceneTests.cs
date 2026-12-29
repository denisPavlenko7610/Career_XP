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
		private const double InstantActivitySpeed = 100000d;

		private SessionShellScreen _shell;
		private GameSession _session;
		private GameSessionProjectionQueryService _projectionQuery;
		private ActivityRunner _activities;
		private VisualElement _root;
		private ClassicCatalog _catalog;
		private string _bestJobName;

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

			Submit(RoomDockView.LifeButtonName);
			yield return null;
			Submit(RoomSectionView.OptionPrefix + "classic.food.2");
			yield return null;
			yield return null;

			Assert.AreEqual(14800, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual("$148", _root.Q<Label>(RoomView.MoneyName).text);
			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back returns from the section to the room");
			Assert.IsFalse(_shell.View.TryNavigateBack(), "Back from the room leaves it to the menu");
		}

		[UnityTest]
		public IEnumerator Room_UnaffordableMealNamesTheShortageAndLeadsToWork()
		{
			yield return OpenMain();
			yield return StartSession(100, 50, 85);

			Submit(RoomDockView.LifeButtonName);
			yield return null;

			Assert.AreEqual("$1 short", _root.Q<Button>(RoomSectionView.OptionPrefix + "classic.food.2").text);

			Submit(RoomSectionView.OptionPrefix + "classic.food.2");
			yield return null;

			Assert.AreEqual(100, _session.State.Character.Wallet.Balance.Cents);
			Assert.IsNotNull(_root.Q<Button>(RoomSectionView.OptionPrefix + "classic.action.work_2"));
		}

		[UnityTest]
		public IEnumerator Room_DockOpensEverySectionFromEveryOtherInOnePress()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Dictionary<string, RoomOptionKind> sections = new Dictionary<string, RoomOptionKind>
			{
				{ RoomDockView.WorkButtonName, RoomOptionKind.Work },
				{ RoomDockView.StudyButtonName, RoomOptionKind.Course },
				{ RoomDockView.PcButtonName, RoomOptionKind.Part },
				{ RoomDockView.LifeButtonName, RoomOptionKind.Food },
				{ RoomDockView.CityButtonName, RoomOptionKind.Deposit }
			};

			foreach (string from in sections.Keys)
			{
				foreach (KeyValuePair<string, RoomOptionKind> to in sections)
				{
					Submit(from);
					Submit(to.Key);
					yield return null;

					VisualElement scene = _root.Q<VisualElement>(RoomSectionView.SceneName);
					string sceneClass = "room-section-scene--" + to.Value.ToString().ToLowerInvariant();
					Assert.IsTrue(scene.ClassListContains(sceneClass), from + " to " + to.Key);
					Assert.IsTrue(_root.Q<Button>(to.Key).ClassListContains("room-dock-button--selected"), to.Key);
				}
			}

			Submit(RoomDockView.HomeButtonName);
			yield return null;

			Assert.AreEqual(DisplayStyle.None, _root.Q<VisualElement>(RoomSectionView.RootName).resolvedStyle.display);
			Assert.IsFalse(_shell.View.TryNavigateBack(), "Home is the root of the room");
		}

		[UnityTest]
		public IEnumerator Room_HeadlineOpensNewsAndTemporaryWork()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Assert.AreEqual("1970", _root.Q<Label>(RoomView.YearName).text);
			Assert.AreEqual("1", _root.Q<Label>(RoomView.DayName).text);
			Assert.AreEqual("08:00", _root.Q<Label>(RoomView.TimeName).text);
			Assert.IsTrue(_shell.View.CurrentEra == "mainframe" && _root.Q<VisualElement>(RoomView.RootName).ClassListContains(RoomEra.ClassPrefix + "mainframe"));
			Assert.IsTrue(_root.Q<VisualElement>(className: "shell-root").ClassListContains(RoomEra.ClassPrefix + "mainframe"));
			Assert.AreEqual("Queues at the computing centre", _root.Q<Label>(RoomView.HeadlineName).text);

			Submit(RoomView.NewsButtonName);
			yield return null;

			Assert.AreEqual(DisplayStyle.Flex, _root.Q<VisualElement>(RoomNewsView.RootName).resolvedStyle.display);
			Assert.IsNotNull(_root.Q<VisualElement>(RoomNewsView.ArticlePrefix + "world.milestone.punch_queue-0"));
			Assert.AreEqual("+10%", _root.Q<Label>(RoomNewsView.TrendPrefix + "data").text);
			Assert.IsNull(_root.Q<VisualElement>(RoomNewsView.ChoiceName), "The first days have no choice");

			Submit(RoomNewsView.WorkButtonName);
			yield return null;

			Assert.AreEqual(DisplayStyle.None, _root.Q<VisualElement>(RoomNewsView.RootName).resolvedStyle.display);
			_projectionQuery.TryGetProjection(out GameSessionProjection projection);
			CareerGigProjection vacancy = projection.CareerWork.Gigs[0];
			Assert.IsTrue(vacancy.IsVacancy);
			Assert.IsNotNull(_root.Q<Button>(RoomSectionView.OptionPrefix + vacancy.Id.Value));

			Submit(RoomDockView.HomeButtonName);
			Submit(RoomView.NewsButtonName);
			yield return null;

			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back returns from the news to the room");
			Assert.AreEqual(DisplayStyle.None, _root.Q<VisualElement>(RoomNewsView.RootName).resolvedStyle.display);
		}

		[UnityTest]
		public IEnumerator Room_NewsChoiceIsDecidedOnce()
		{
			yield return OpenMain();
			yield return StartSession(1000000, 80, 85);

			_session.State.Clock.Advance(3L * GameCalendar.MinutesPerDay);
			_shell.View.RefreshProjection();
			yield return null;

			_projectionQuery.TryGetProjection(out GameSessionProjection before);
			WorldChoiceProjection choice = before.World.Choice;
			Submit(RoomView.NewsButtonName);
			yield return null;

			Submit(RoomNewsView.OptionPrefix + "0");
			yield return null;
			yield return null;

			Assert.AreEqual(
				before.Snapshot.MoneyMinor + choice.Options[0].Outcome.MoneyMinor,
				_session.State.Character.MoneyMinor);
			_projectionQuery.TryGetProjection(out GameSessionProjection after);
			Assert.IsTrue(after.World.Choice.IsResolved);
			Assert.IsNull(_root.Q<Button>(RoomNewsView.OptionPrefix + "0"), "A made decision cannot be repeated");
		}

		[UnityTest]
		public IEnumerator Room_SceneHasNoIconButtonsAndItsObjectsStillOpenSections()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			RoomSceneView scene = FindScene();
			Assert.IsNull(scene.Q<Button>(), "The dock is the only menu of the room");

			VisualElement fridge = scene.Q<VisualElement>(RoomSceneView.ObjectPrefix + "fridge");

			using (ClickEvent click = ClickEvent.GetPooled())
			{
				click.target = fridge;
				fridge.SendEvent(click);
			}

			yield return null;

			Assert.IsTrue(_root.Q<Button>(RoomDockView.LifeButtonName).ClassListContains("room-dock-button--selected"));
		}

		[UnityTest]
		public IEnumerator Room_GoalStepsOpenTheSectionThatSolvesThem()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Submit(RoomGoalView.StepName(RoomGoalStepKind.Course));
			yield return null;

			Assert.IsTrue(_root.Q<Button>(RoomDockView.StudyButtonName).ClassListContains("room-dock-button--selected"));

			Submit(RoomDockView.HomeButtonName);
			Submit(RoomGoalView.StepName(RoomGoalStepKind.PcRating));
			yield return null;

			Assert.IsTrue(_root.Q<Button>(RoomDockView.PcButtonName).ClassListContains("room-dock-button--selected"));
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
		public IEnumerator Room_JobButtonInWorkPerformsTheBestJob()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			SubmitBestJob();
			yield return null;
			yield return null;

			Assert.Greater(_session.State.Character.Wallet.Balance.Cents, 15000);
		}

		[UnityTest]
		public IEnumerator Room_WorkPaysOnlyAfterTheBarFills()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);
			_activities.Speed = 1d;
			long startingMinute = _session.State.Clock.TotalMinutes;

			SubmitBestJob();
			yield return null;
			yield return null;

			VisualElement bar = _root.Q<VisualElement>(ActivityProgressView.RootName);
			Assert.IsTrue(_activities.IsRunning);
			Assert.AreEqual(DisplayStyle.Flex, bar.resolvedStyle.display);
			Assert.IsNotEmpty(_root.Q<Label>(ActivityProgressView.TitleName).text);
			Assert.IsFalse(_root.Q<Button>(_bestJobName).enabledSelf);
			Assert.AreEqual(15000, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual(startingMinute, _session.State.Clock.TotalMinutes);

			_shell.Menu.ShowMenu();
			double paused = _activities.Progress;
			yield return null;
			yield return null;

			Assert.AreEqual(paused, _activities.Progress, "The menu pauses the activity");

			_shell.Menu.Hide();
			_activities.Speed = InstantActivitySpeed;
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents > 15000);

			Assert.Greater(_session.State.Character.Wallet.Balance.Cents, 15000);
			Assert.Greater(_session.State.Clock.TotalMinutes, startingMinute);
			Assert.IsFalse(_activities.IsRunning);
			Assert.AreEqual(DisplayStyle.None, bar.style.display.value);
		}

		[UnityTest]
		public IEnumerator Room_SecondActionIsRefusedWhileAnActivityRuns()
		{
			yield return OpenMain();
			yield return StartSession(15000, 40, 85);
			_activities.Speed = 1d;
			long startingMinute = _session.State.Clock.TotalMinutes;

			SubmitBestJob();
			yield return null;
			Assert.IsTrue(_activities.IsRunning);
			string runningNameKey = _activities.NameKey;

			Submit(ProfilePanelView.QuickFoodButtonName);
			yield return null;
			yield return null;

			Assert.IsTrue(_activities.IsRunning);
			Assert.AreEqual(runningNameKey, _activities.NameKey);
			Assert.AreEqual(40, _session.State.Character.Satiety);
			Assert.AreEqual(startingMinute, _session.State.Clock.TotalMinutes);
			Assert.IsTrue(_root.Q<Button>(ProfilePanelView.QuickFoodButtonName).enabledSelf, "A refused action stays available");
		}

		[UnityTest]
		public IEnumerator Room_NewSessionCancelsTheRunningActivity()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);
			_activities.Speed = 1d;

			SubmitBestJob();
			yield return null;
			Assert.IsTrue(_activities.IsRunning);

			yield return StartSession(20000, 80, 85);

			Assert.IsFalse(_activities.IsRunning);
			Assert.AreEqual(20000, _session.State.Character.Wallet.Balance.Cents);
			Submit(RoomDockView.WorkButtonName);
			Assert.IsTrue(_root.Q<Button>(_bestJobName).enabledSelf);
		}

		[UnityTest]
		[Timeout(300000)]
		public IEnumerator Room_RecommendedStepsReachJunior()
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
				RoomOption step = RoomOptionBuilder.GetPromotion(before) ?? RoomOptionBuilder.GetRecommended(before);
				Assert.IsNotNull(step, "The room must always offer a next step");
				string label = step.Id.Value;

				OpenOption(step);
				string optionName = RoomSectionView.OptionName(step);
				yield return WaitUntil(() => _root.Q<Button>(optionName).enabledSelf);

				Submit(optionName);
				GameSessionProjection after = before;
				yield return WaitUntil(() =>
					_projectionQuery.TryGetProjection(out after)
					&& after.Revision > before.Revision
					&& !_activities.IsRunning);

				Assert.Greater(after.Revision, before.Revision, "The option did nothing: " + label + ", activity running: " + _activities.IsRunning);
				rank = after.CareerWork.CurrentRank.Rank;
				if (step.Kind == RoomOptionKind.Promotion)
				{
					VisualElement promotionScene = _root.Q<VisualElement>(SessionShellView.PromotionSceneName);
					yield return WaitUntil(() => promotionScene.style.display.value == DisplayStyle.Flex);
					Assert.AreEqual(DisplayStyle.Flex, promotionScene.style.display.value);
					Submit(SessionShellView.PromotionSceneContinueName);
				}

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
		public IEnumerator Room_CityOpensHousingAndBackReturnsToTheRoom()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);

			Submit(RoomDockView.CityButtonName);
			Submit(RoomSectionView.TabName(RoomOptionKind.Housing));
			yield return null;

			Assert.IsTrue(_shell.View.IsRoomVisible);
			Assert.IsTrue(_shell.View.TryNavigateBack(), "Back leaves the city");
			Assert.IsFalse(_shell.View.TryNavigateBack(), "Back from the room leaves it to the menu");

			Submit(RoomDockView.CityButtonName);
			Submit(RoomSectionView.TabName(RoomOptionKind.Business));
			Submit(RoomSectionView.MoreButtonName);
			yield return null;
			yield return null;

			Assert.IsFalse(_shell.View.IsRoomVisible);
			Assert.AreEqual("classic.finance", _shell.View.CurrentTabId);

			Submit(SessionShellView.RoomButtonName);
			yield return null;

			Assert.IsTrue(_shell.View.IsRoomVisible);
		}

		[UnityTest]
		public IEnumerator Room_SleepMovesTheHeroToBedAndWorkKeepsThemAtTheDesk()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 40);

			RoomSceneView scene = FindScene();
			_activities.Speed = 0.001d;

			Assert.IsTrue(_activities.TryStart("classic.rest.2.name", 480, () => { }, () => { }));
			Assert.AreEqual(RoomPose.Sleeping, scene.Pose);
			Assert.AreEqual(DisplayStyle.Flex, scene.Q<VisualElement>(className: "room-sleeper").style.display.value);

			_activities.Cancel();
			Assert.AreEqual(RoomPose.Idle, scene.Pose);
			Assert.AreEqual(DisplayStyle.None, scene.Q<VisualElement>(className: "room-sleeper").style.display.value);

			Assert.IsTrue(_activities.TryStart("classic.action.work_1.name", 60, () => { }, () => { }));
			Assert.AreEqual(RoomPose.Working, scene.Pose);
			_activities.Cancel();
		}

		[UnityTest]
		public IEnumerator Room_AnimationsStopWhenTheSettingIsOff()
		{
			yield return OpenMain();
			bool previous = _shell.Menu.AnimationsEnabled;

			try
			{
				yield return StartSession(15000, 80, 85);

				RoomSceneView scene = FindScene();
				VisualElement head = scene.Q<VisualElement>(className: "room-hero-head");
				_shell.Menu.SetAnimationsEnabled(true);
				yield return null;
				Assert.AreEqual(!_shell.Menu.IsVisible, scene.IsMotionEnabled);

				_shell.Menu.SetAnimationsEnabled(false);
				yield return null;
				Assert.IsFalse(scene.IsMotionEnabled);
				Assert.AreEqual(RoomCatState.Asleep, scene.CatState);

				Translate still = head.style.translate.value;
				yield return new WaitForSeconds(0.3f);
				Assert.AreEqual(still, head.style.translate.value);
			}
			finally
			{
				_shell.Menu.SetAnimationsEnabled(previous);
			}
		}

		[Test]
		public void Scene_CatWakesWhenPettedAndSettlesWhenMotionStops()
		{
			RoomCatView cat = new RoomCatView(new VisualElement());
			cat.SetRange(-100f, 0f);
			Assert.AreEqual(RoomCatState.Asleep, cat.State);

			cat.Pet();
			Assert.AreEqual(RoomCatState.Awake, cat.State);

			bool hasWalked = false;

			for (int step = 0; step < 3000; step++)
			{
				cat.Animate(step * 0.1f, 0.1f);
				hasWalked |= cat.State == RoomCatState.Walking;
			}

			Assert.IsTrue(hasWalked, "The cat walks sooner or later");
			cat.ShowStill();
			Assert.AreEqual(RoomCatState.Asleep, cat.State);
		}

		[Test]
		public void Scene_CatTailAndTorsoShareBreathingTransform()
		{
			VisualElement root = new VisualElement();
			RoomCatView cat = new RoomCatView(root);
			VisualElement tail = root.Q<VisualElement>(className: "room-cat-tail");
			VisualElement torso = root.Q<VisualElement>(className: "room-cat-body");

			cat.Animate(0.95f, 0.1f);

			Assert.AreSame(torso.parent, tail.parent);
			Assert.Greater(torso.parent.style.scale.value.value.y, 1f);
			Assert.AreEqual(StyleKeyword.Null, torso.style.scale.keyword);

			cat.Pet();
			cat.Animate(0f, 0.15f);
			cat.Animate(0f, 0.15f);

			Assert.Greater(tail.style.rotate.value.angle.value, 0f);

			cat.ShowStill();

			Assert.AreEqual(0f, tail.style.rotate.value.angle.value);
			Assert.AreEqual(1f, torso.parent.style.scale.value.value.y);
		}

		[UnityTest]
		public IEnumerator Scene_ArrangesFurnitureForPhonesAndTablets()
		{
			yield return OpenMain();

			RoomSceneView scene = new RoomSceneView();
			_root.Q<VisualElement>(className: "shell-root").Add(scene);
			scene.style.right = StyleKeyword.Auto;
			scene.style.bottom = StyleKeyword.Auto;
			scene.style.width = 390f;
			scene.style.height = 640f;
			yield return null;
			yield return null;

			VisualElement plant = scene.Q<VisualElement>(RoomSceneView.ObjectPrefix + "plant");
			Assert.IsFalse(scene.IsWide);
			Assert.AreEqual(DisplayStyle.None, plant.resolvedStyle.display);

			scene.style.width = 720f;
			scene.style.height = 700f;
			yield return null;
			yield return null;

			Assert.IsTrue(scene.IsWide);
			Assert.AreEqual(DisplayStyle.Flex, plant.resolvedStyle.display);
			Assert.LessOrEqual(plant.layout.xMax, 720f + 10f);
			scene.RemoveFromHierarchy();
		}

		[UnityTest]
		public IEnumerator Room_BankDepositsAndWithdrawsEverything()
		{
			yield return OpenMain();
			yield return StartSession(10000, 80, 85);

			Submit(RoomDockView.CityButtonName);
			Submit(RoomSectionView.OptionPrefix + "classic.bank.put_small");
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents == 0);

			Assert.AreEqual(0, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual(10000, _session.State.Bank.DepositBalance.Cents);

			yield return null;
			Submit(RoomSectionView.OptionPrefix + "classic.bank.take_all");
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

			Submit(RoomDockView.CityButtonName);
			Submit(RoomSectionView.TabName(RoomOptionKind.Transport));
			Submit(RoomSectionView.OptionName(transport));
			yield return null;
			Submit(PropertyPanelView.CancelButtonName);
			yield return null;

			Assert.AreEqual(15000, _session.State.Character.Wallet.Balance.Cents);

			Submit(RoomSectionView.OptionName(transport));
			yield return null;
			Submit(PropertyPanelView.ConfirmButtonName);
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 15000);

			Assert.AreEqual(15000 + transport.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);

			yield return null;
			Assert.IsNotNull(_root.Q<Button>(RoomSectionView.OptionName(transport) + "-sell"));
		}

		[UnityTest]
		public IEnumerator Room_ShopKeepsBusinessesLockedForABeginner()
		{
			yield return OpenMain();
			yield return StartSession(10000000, 80, 85);

			Submit(RoomDockView.CityButtonName);
			Submit(RoomSectionView.TabName(RoomOptionKind.Business));
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			RoomOption business = RoomOptionBuilder.GetBusinesses(projection)[0];
			Assert.IsFalse(business.IsAvailable);

			Submit(RoomSectionView.OptionName(business));
			yield return null;

			Assert.AreEqual(10000000, _session.State.Character.Wallet.Balance.Cents);
			Assert.AreEqual(DisplayStyle.None, _root.Q<VisualElement>(RoomSectionView.RootName).resolvedStyle.display, "A rank lock leads to the goal");
		}

		[UnityTest]
		public IEnumerator Room_StudyTabBuysACourseThenStudiesIt()
		{
			yield return OpenMain();
			yield return StartSession(500000, 80, 85);

			Submit(RoomDockView.StudyButtonName);
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection before));
			RoomOption offer = RoomOptionBuilder.GetStudy(before)[0];
			Assert.AreEqual(RoomOptionKind.CourseBuy, offer.Kind);

			Submit(RoomSectionView.OptionName(offer));
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 500000);

			Assert.AreEqual(500000 + offer.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);
			long minuteBeforeStudy = _session.State.Clock.TotalMinutes;

			yield return WaitUntil(() => _root.Q<Button>(RoomSectionView.OptionName(offer)).enabledSelf);
			Submit(RoomSectionView.OptionName(offer));
			yield return WaitUntil(() => _session.State.Clock.TotalMinutes > minuteBeforeStudy);

			Assert.Greater(_session.State.Clock.TotalMinutes, minuteBeforeStudy);
		}

		[UnityTest]
		public IEnumerator Room_PcAndProgramTabsBuyAndRefuse()
		{
			yield return OpenMain();
			yield return StartSession(10000, 80, 85);

			Submit(RoomDockView.PcButtonName);
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			RoomOption upgrade = RoomOptionBuilder.GetParts(projection)[0];
			Assert.IsTrue(upgrade.IsAvailable);
			Assert.Greater(upgrade.RatingAfter, upgrade.RatingBefore);

			Submit(RoomSectionView.OptionName(upgrade));
			yield return WaitUntil(() => _session.State.Character.Wallet.Balance.Cents < 10000);

			Assert.AreEqual(10000 + upgrade.MoneyDeltaMinor, _session.State.Character.Wallet.Balance.Cents);

			yield return StartSession(0, 80, 85);
			Submit(RoomDockView.PcButtonName);
			Submit(RoomSectionView.TabName(RoomOptionKind.Software));
			yield return null;

			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection broke));

			foreach (RoomOption program in RoomOptionBuilder.GetSoftware(broke))
			{
				Assert.IsFalse(program.IsAvailable, program.Id.Value);
			}

			Assert.IsNull(_root.Q<Button>(RoomSectionView.MoreButtonName));
		}

		[UnityTest]
		public IEnumerator Room_PurchasesUpdateTheSceneAndContinueRestoresIt()
		{
			string saveVariable = ApplicationInstaller.SaveDirectoryVariable;
			string previousSaveDirectory = System.Environment.GetEnvironmentVariable(saveVariable);
			string saveDirectory = Path.Combine(Path.GetTempPath(), "CareerXP.RoomLook." + System.Guid.NewGuid().ToString("N"));
			System.Environment.SetEnvironmentVariable(saveVariable, saveDirectory);

			try
			{
				yield return OpenMain();
				yield return StartSession(500000, 80, 85);

				RoomSceneView scene = FindScene();
				VisualElement desk = scene.Q<VisualElement>(RoomSceneView.ObjectPrefix + "desk");
				long minute = _session.State.Clock.TotalMinutes;
				Assert.IsFalse(desk.ClassListContains("room-desk--1"));
				Assert.IsFalse(scene.ClassListContains("room-look--purchased-rug"));
				Assert.IsFalse(scene.ClassListContains("room-finish--warm"));

				Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
				RoomOption monitor = FindOption(RoomOptionBuilder.GetParts(projection), "classic.pc.monitor.2");
				yield return SubmitAvailableRoomPurchase(monitor);
				yield return WaitUntil(() => desk.ClassListContains("room-desk--1"));
				Assert.IsTrue(desk.ClassListContains("room-desk--1"));

				Assert.IsTrue(_projectionQuery.TryGetProjection(out projection));
				RoomOption rug = FindOption(RoomOptionBuilder.GetGoods(projection), "classic.goods.rug");
				yield return SubmitAvailableRoomPurchase(rug);
				yield return WaitUntil(() => scene.ClassListContains("room-look--purchased-rug"));
				Assert.IsTrue(scene.ClassListContains("room-look--purchased-rug"));

				Assert.IsTrue(_projectionQuery.TryGetProjection(out projection));
				RoomOption housing = FindOption(RoomOptionBuilder.GetHousing(projection), "classic.housing.03");
				yield return SubmitAvailableRoomPurchase(housing);
				yield return WaitUntil(() => scene.ClassListContains("room-finish--warm"));
				Assert.IsTrue(scene.ClassListContains("room-finish--warm"));
				Assert.AreEqual(minute, _session.State.Clock.TotalMinutes);

				Assert.IsTrue(_projectionQuery.TryGetProjection(out projection));
				RoomOption nextMonitor = FindOption(RoomOptionBuilder.GetParts(projection), "classic.pc.monitor.3");
				OpenOption(nextMonitor);
				string nextMonitorButton = RoomSectionView.OptionName(nextMonitor);
				yield return WaitUntil(() => _root.Q<Button>(nextMonitorButton)?.enabledInHierarchy == true);
				Assert.IsTrue(_root.Q<Button>(nextMonitorButton)?.enabledInHierarchy == true);

				SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
				GameSessionLifecycleService lifecycle = scope.Container.Resolve<GameSessionLifecycleService>();
				yield return StartSession(0, 80, 85);
				Assert.IsFalse(scene.ClassListContains("room-look--purchased-rug"));

				System.Threading.Tasks.Task<SessionTransitionResult> continued = lifecycle.ContinueAsync();
				yield return WaitUntil(() => continued.IsCompleted);
				Assert.IsTrue(continued.IsCompleted, "Continue must load the saved session");
				Assert.IsTrue(continued.GetAwaiter().GetResult().Succeeded);
				yield return WaitUntil(() => scene.ClassListContains("room-finish--warm"));

				Assert.IsTrue(desk.ClassListContains("room-desk--1"));
				Assert.IsTrue(scene.ClassListContains("room-look--purchased-rug"));
				Assert.IsTrue(scene.ClassListContains("room-finish--warm"));
				Assert.AreEqual(minute, _session.State.Clock.TotalMinutes);
			}
			finally
			{
				System.Environment.SetEnvironmentVariable(saveVariable, previousSaveDirectory);
				if (Directory.Exists(saveDirectory))
				{
					Directory.Delete(saveDirectory, true);
				}
			}
		}

		private IEnumerator SubmitAvailableRoomPurchase(RoomOption option)
		{
			OpenOption(option);
			string name = RoomSectionView.OptionName(option);
			yield return WaitUntil(() => _root.Q<Button>(name)?.enabledInHierarchy == true);
			Assert.IsTrue(_root.Q<Button>(name)?.enabledInHierarchy == true, name);
			Submit(name);
		}

		private static RoomOption FindOption(IReadOnlyList<RoomOption> options, string id)
		{
			foreach (RoomOption option in options)
			{
				if (option.Id.Value == id)
				{
					Assert.IsTrue(option.IsAvailable, id);

					return option;
				}
			}

			throw new AssertionException("Missing room option " + id);
		}

		private static IEnumerator WaitUntil(System.Func<bool> condition)
		{
			float deadline = Time.realtimeSinceStartup + 5f;

			for (int frame = 0; !condition() && (frame < 120 || Time.realtimeSinceStartup < deadline); frame++)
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
				new[] { RoomDockView.WorkButtonName },
				new[] { RoomDockView.StudyButtonName },
				new[] { RoomDockView.PcButtonName },
				new[] { RoomDockView.PcButtonName, RoomSectionView.TabName(RoomOptionKind.Software) },
				new[] { RoomDockView.LifeButtonName },
				new[] { RoomDockView.LifeButtonName, RoomSectionView.TabName(RoomOptionKind.Rest) },
				new[] { RoomDockView.CityButtonName },
				new[] { RoomDockView.CityButtonName, RoomSectionView.TabName(RoomOptionKind.Housing) },
				new[] { RoomDockView.CityButtonName, RoomSectionView.TabName(RoomOptionKind.Business) },
				new[] { RoomDockView.CityButtonName, RoomSectionView.TabName(RoomOptionKind.Transport) }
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
		public void RoomScene_ReplacesOwnedFurnitureAndRewardsWhenLookChanges()
		{
			RoomSceneView scene = new RoomSceneView();
			VisualElement desk = scene.Q<VisualElement>("room-object-desk");
			VisualElement diploma = scene.Q<VisualElement>("room-object-diploma-second");
			VisualElement trophy = scene.Q<VisualElement>(className: "room-trophy");

			scene.SetLook(new RoomLook(2, 2, true, false, true, RoomFinish.Light), true);

			Assert.IsTrue(desk.ClassListContains("room-desk--2"));
			Assert.AreEqual(Visibility.Visible, diploma.style.visibility.value);
			Assert.AreEqual(DisplayStyle.Flex, trophy.style.display.value);
			Assert.IsTrue(scene.ClassListContains("room-finish--light"));
			Assert.IsTrue(scene.ClassListContains("room-look--purchased-rug"));

			scene.SetLook(default, false);

			Assert.IsFalse(desk.ClassListContains("room-desk--2"));
			Assert.AreEqual(Visibility.Hidden, diploma.style.visibility.value);
			Assert.AreEqual(DisplayStyle.None, trophy.style.display.value);
			Assert.IsFalse(scene.ClassListContains("room-finish--light"));
			Assert.IsFalse(scene.ClassListContains("room-look--purchased-rug"));
		}

		[UnityTest]
		public IEnumerator Room_SectionScenesFollowTheRoomPhaseAcrossMidnight()
		{
			yield return OpenMain();
			yield return StartSession(10000, 80, 85);

			RoomSceneView room = FindScene();
			VisualElement shade = _root.Q<VisualElement>(RoomSectionView.SceneName)
				.Q<VisualElement>(className: "room-section-shade");
			string[] docks =
			{
				RoomDockView.WorkButtonName,
				RoomDockView.StudyButtonName,
				RoomDockView.PcButtonName,
				RoomDockView.LifeButtonName,
				RoomDockView.CityButtonName
			};
			int[] hours = { 16, 17, 20, 21, 24, 29, 30 };
			string[] phases = { "day", "evening", "evening", "night", "night", "night", "day" };
			float[] opacities = { 0f, 0.22f, 0.22f, 0.46f, 0.46f, 0.46f, 0f };
			int hour = 8;

			Submit(docks[0]);
			for (int index = 0; index < hours.Length; index++)
			{
				_session.State.Clock.Advance((hours[index] - hour) * GameCalendar.MinutesPerHour);
				_shell.View.RefreshProjection();
				hour = hours[index];
				yield return null;

				Assert.AreEqual(phases[index], room.Phase);
				Assert.AreEqual(opacities[index], shade.resolvedStyle.backgroundColor.a, 0.005f);
				foreach (string dock in docks)
				{
					Submit(dock);
					yield return null;

					Assert.IsTrue(shade.ClassListContains("room-shade--" + room.Phase), dock);
					Assert.AreEqual(opacities[index], shade.resolvedStyle.backgroundColor.a, 0.005f, dock);
				}
			}
		}

		[Test]
		public void RoomScene_PicksTheSkyFromTheGameHour()
		{
			Assert.AreEqual("night", RoomSceneView.GetPhase(5));
			Assert.AreEqual("day", RoomSceneView.GetPhase(6));
			Assert.AreEqual("evening", RoomSceneView.GetPhase(17));
			Assert.AreEqual("night", RoomSceneView.GetPhase(21));
		}

		private RoomSceneView FindScene()
		{
			return _root.Q<VisualElement>(RoomView.RootName).Q<RoomSceneView>();
		}

		private IEnumerator OpenMain()
		{
			yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
			yield return null;

			SessionLifetimeScope scope = Object.FindObjectsByType<SessionLifetimeScope>()[0];
			ILocalizationService localization = scope.Container.Resolve<ILocalizationService>();
			yield return localization.SetLocaleAsync("en");

			ClassicCatalogProvider catalogProvider = scope.Container.Resolve<ClassicCatalogProvider>();

			float deadline = Time.realtimeSinceStartup + 20f;

			while (!catalogProvider.IsLoaded && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsTrue(catalogProvider.IsLoaded, "The classic catalog must load before showing the room");
			_catalog = catalogProvider.Catalog;
			_session = scope.Container.Resolve<GameSession>();
			_projectionQuery = scope.Container.Resolve<GameSessionProjectionQueryService>();
			_activities = scope.Container.Resolve<ActivityRunner>();
			_activities.Speed = InstantActivitySpeed;
			_shell = Object.FindObjectsByType<SessionShellScreen>()[0];
			_root = _shell.GetComponent<UIDocument>().rootVisualElement;
		}

		[UnityTest]
		public IEnumerator Room_BusinessIncomeDripsAndPausesInTheMenu()
		{
			yield return OpenMain();
			yield return StartSession(15000, 80, 85);
			Assert.IsTrue(_session.State.Businesses.TryPurchase(
				ContentId.Create("classic.business.09"),
				BusinessSnapshot.PlayerOwnerId,
				480));
			_shell.View.RefreshProjection();
			long minute = _session.State.Clock.TotalMinutes;
			Label money = _root.Q<Label>(RoomView.MoneyName);
			string moneyBefore = money.text;

			yield return new WaitForSecondsRealtime(1.5f);
			yield return WaitUntil(() => _session.State.Character.MoneyMinor > 15000);

			Assert.Greater(_session.State.Character.MoneyMinor, 15000);
			Assert.AreEqual(minute, _session.State.Clock.TotalMinutes);
			Assert.AreNotEqual(moneyBefore, money.text);
			Assert.AreEqual(DisplayStyle.Flex, _root.Q<Label>(RoomView.IncomeName).resolvedStyle.display);

			_shell.Menu.ShowMenu();
			long paused = _session.State.Character.MoneyMinor;
			yield return new WaitForSecondsRealtime(1.5f);

			Assert.AreEqual(paused, _session.State.Character.MoneyMinor, "The menu pauses business income");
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

		private void SubmitBestJob()
		{
			Assert.IsTrue(_projectionQuery.TryGetProjection(out GameSessionProjection projection));
			RoomOption job = RoomOptionBuilder.GetBestJob(projection);
			Assert.IsNotNull(job);
			_bestJobName = RoomSectionView.OptionName(job);
			SubmitOption(job);
		}

		private void SubmitOption(RoomOption option)
		{
			OpenOption(option);
			Submit(RoomSectionView.OptionName(option));
		}

		private void OpenOption(RoomOption option)
		{
			Dictionary<RoomSection, string> docks = new Dictionary<RoomSection, string>
			{
				{ RoomSection.Work, RoomDockView.WorkButtonName },
				{ RoomSection.Study, RoomDockView.StudyButtonName },
				{ RoomSection.Pc, RoomDockView.PcButtonName },
				{ RoomSection.Life, RoomDockView.LifeButtonName },
				{ RoomSection.City, RoomDockView.CityButtonName }
			};
			Submit(docks[RoomSectionMap.GetSection(option.Kind)]);
			RoomOptionKind listKind = RoomSectionMap.GetListKind(option.Kind);

			if (_root.Q<Button>(RoomSectionView.TabName(listKind)) != null)
			{
				Submit(RoomSectionView.TabName(listKind));
			}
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
