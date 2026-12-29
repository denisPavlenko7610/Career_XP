using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomView : IDisposable
	{
		public const string RootName = "room";
		public const string MoneyName = "room-money";
		public const string IncomeName = "room-income";
		public const string TimeName = "room-time";
		public const string SatietyName = "room-satiety";
		public const string EnergyName = "room-energy";
		public const string MenuButtonName = "room-menu";
		public const string NewsButtonName = "room-news-open";
		public const string HeadlineName = "room-news-headline";
		public const string DayName = "room-day";
		public const string YearName = "room-year";

		private const float TopInset = 72f;
		private const float BottomGap = 10f;

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly RoomSceneView _scene;
		private readonly RoomSectionView _section;
		private readonly RoomDockView _dock;
		private readonly RoomNewsView _news;
		private readonly Button _headline;
		private readonly Label _headlineTitle;
		private readonly Label _headlineText;
		private readonly VisualElement _headlineBadge;
		private readonly RoomGoalView _goal;
		private readonly Label _money;
		private readonly Label _income;
		private readonly Label _time;
		private readonly Label _day;
		private readonly Label _year;
		private readonly NeedRingView _satietyRing;
		private readonly NeedRingView _energyRing;
		private readonly Label _satiety;
		private readonly Label _energy;
		private readonly VisualElement _top;
		private readonly VisualElement _bottom;
		private GameSessionProjection _projection;
		private Guid _operationId;
		private float _safeTop;
		private bool _commandBusy;
		private bool _disposed;

		public RoomView(ILocalizationService localization)
		{
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("room");
			_scene = new RoomSceneView();
			_root.Add(_scene);
			_scene.MakeInteractive("window", () => Open(RoomOptionKind.Deposit));
			_scene.MakeInteractive("desk", () => Open(RoomOptionKind.Work));
			_scene.MakeInteractive("hero", () => Open(RoomOptionKind.Work));
			_scene.MakeInteractive("fridge", () => Open(RoomOptionKind.Food));
			_scene.MakeInteractive("bed", () => Open(RoomOptionKind.Rest));
			_scene.EnableCatPetting();

			_bottom = RoomElements.CreateElement(_root, "room-bottom");
			VisualElement papers = RoomElements.CreateElement(_bottom, "room-papers");
			_headline = RoomElements.CreateButton(papers, NewsButtonName, "room-headline", OpenNews);
			_headlineTitle = RoomElements.CreateLabel(_headline, "room-news-paper", "room-headline-title");
			_headlineText = RoomElements.CreateLabel(_headline, HeadlineName, "room-headline-text");
			_headlineBadge = RoomElements.CreateElement(_headline, "room-headline-badge");
			_goal = new RoomGoalView(localization, papers, OnGoalSelected, OnGoalStepSelected);
			_bottom.Add(_goal);
			_bottom.RegisterCallback<GeometryChangedEvent>(change => UpdateInsets());
			_root.RegisterCallback<GeometryChangedEvent>(change => UpdateInsets());

			_section = new RoomSectionView(localization, Submit, Open, OnSolutionRequested, OnMoreRequested);
			_root.Add(_section);
			_news = new RoomNewsView(
				localization,
				command => WorldChoiceSubmitted?.Invoke(command),
				() => Open(RoomOptionKind.Work));
			_root.Add(_news);

			_top = RoomElements.CreateElement(_root, "room-top");
			VisualElement calendar = RoomElements.CreateElement(_top, "room-calendar");
			_year = RoomElements.CreateLabel(calendar, YearName, "room-year");
			_day = RoomElements.CreateLabel(calendar, DayName, "room-day");
			_time = RoomElements.CreateLabel(calendar, TimeName, "room-time");
			VisualElement wallet = RoomElements.CreateElement(_top, "room-wallet");
			_money = RoomElements.CreateLabel(wallet, MoneyName, "room-money");
			_income = RoomElements.CreateLabel(wallet, IncomeName, "room-income");
			RoomElements.CreateElement(_top, "room-top-spacer");
			_satietyRing = AddNeed(_top, SatietyName, "food", RoomOptionKind.Food, out _satiety);
			_energyRing = AddNeed(_top, EnergyName, "energy", RoomOptionKind.Rest, out _energy);
			Button menu = RoomElements.CreateButton(_top, MenuButtonName, "room-menu", () => MenuRequested?.Invoke());
			RoomElements.AddIcon(menu, "settings");

			_dock = new RoomDockView(localization, OpenSection);
			_root.Add(_dock);
			RefreshLocalizedText();
		}

		public event Action<PerformActionCommand> ActionSubmitted;

		public event Action<ContentId> GigSubmitted;

		public event Action<ContentId> PromotionSubmitted;

		public event Action<ContentId> CoursePurchaseSubmitted;

		public event Action<ContentId> CourseStudySubmitted;

		public event Action<ContentId> PartPurchaseSubmitted;

		public event Action<ContentId> SoftwarePurchaseSubmitted;

		public event Action<ContentId> GoodsPurchaseSubmitted;

		public event Action MenuRequested;

		public event Action CityRequested;

		public event Action<BankTransferCommand> BankTransferSubmitted;

		public event Action<PropertyPanelAction> PropertyRequested;

		public event Action<BusinessPanelAction> BusinessRequested;

		public event Action ProfileRequested;

		public event Action StudyRequested;

		public event Action TournamentRequested;

		public event Action PcRequested;

		public event Action<WorldChoiceCommand> WorldChoiceSubmitted;

		public VisualElement Root
		{
			get { return _root; }
		}

		public RoomSection CurrentSection { get; private set; }

		public string Era { get; private set; } = RoomEra.Default;

		private bool IsBusy
		{
			get { return _commandBusy || _operationId != Guid.Empty; }
		}

		public void OpenSection(RoomSection section)
		{
			IReadOnlyList<RoomOptionKind> kinds = RoomSectionMap.GetKinds(section);

			if (kinds.Count == 0)
			{
				ShowHome();
			}
			else if (section != CurrentSection)
			{
				Open(kinds[0]);
			}
		}

		public void Open(RoomOptionKind kind)
		{
			if (_disposed || _projection == null)
			{
				return;
			}

			CurrentSection = RoomSectionMap.GetSection(kind);
			_scene.style.display = DisplayStyle.None;
			_bottom.style.display = DisplayStyle.None;
			_dock.Select(CurrentSection);
			_news.Close();
			_section.Open(_projection, kind);
			_section.SetBusy(IsBusy);
		}

		public void OpenNews()
		{
			if (_disposed || _projection?.World == null)
			{
				return;
			}

			CurrentSection = RoomSection.News;
			_section.Close();
			_scene.style.display = DisplayStyle.None;
			_bottom.style.display = DisplayStyle.None;
			_dock.Select(CurrentSection);
			_news.Open(_projection.World);
			_news.SetBusy(IsBusy);
		}

		public void ShowHome()
		{
			CurrentSection = RoomSection.Home;
			_section.Close();
			_news.Close();
			_scene.style.display = DisplayStyle.Flex;
			_bottom.style.display = DisplayStyle.Flex;
			_dock.Select(RoomSection.Home);
		}

		public bool GoBack()
		{
			if (CurrentSection == RoomSection.Home)
			{
				return false;
			}

			ShowHome();

			return true;
		}

		public void Display(GameSessionProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			Refresh();
		}

		public void ShowBalance(long moneyMinor)
		{
			if (_projection != null)
			{
				_money.text = RoomText.FormatMoney(moneyMinor, RoomText.GetCulture(_localization.CurrentLocale));
			}
		}

		public void Clear()
		{
			_projection = null;
			_operationId = Guid.Empty;
			_commandBusy = false;
			ShowHome();
			Refresh();
		}

		public void SetBusy(Guid operationId, bool busy)
		{
			if (!busy && operationId != Guid.Empty && operationId == _operationId)
			{
				_operationId = Guid.Empty;
				RefreshBusy();
			}
		}

		public void SetCommandBusy(bool busy)
		{
			_commandBusy = busy;
			RefreshBusy();
		}

		public void SetPose(RoomPose pose)
		{
			_scene.SetPose(pose);
		}

		public void SetMotionEnabled(bool enabled)
		{
			_scene.SetMotionEnabled(enabled);
			_section.SetMotionEnabled(enabled);
		}

		public void SetSafeArea(RectOffset insets)
		{
			_safeTop = insets.top;
			_top.style.marginTop = insets.top;
			_bottom.style.marginBottom = insets.bottom;
			_dock.style.marginBottom = insets.bottom;
			_section.SetSafeBottom(insets.bottom);
			_news.SetSafeArea(insets.top, insets.bottom);
			UpdateInsets();
		}

		public void RefreshLocalizedText()
		{
			_dock.RefreshLocalizedText();
			Refresh();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			ActionSubmitted = null;
			GigSubmitted = null;
			PromotionSubmitted = null;
			CoursePurchaseSubmitted = null;
			CourseStudySubmitted = null;
			PartPurchaseSubmitted = null;
			SoftwarePurchaseSubmitted = null;
			GoodsPurchaseSubmitted = null;
			MenuRequested = null;
			CityRequested = null;
			BankTransferSubmitted = null;
			PropertyRequested = null;
			BusinessRequested = null;
			ProfileRequested = null;
			StudyRequested = null;
			TournamentRequested = null;
			PcRequested = null;
			WorldChoiceSubmitted = null;
			_root.RemoveFromHierarchy();
		}

		private void Refresh()
		{
			if (_projection == null)
			{
				_money.text = string.Empty;
				_income.style.display = DisplayStyle.None;
				_time.text = string.Empty;
				_day.text = string.Empty;
				_year.text = string.Empty;
				_headline.style.display = DisplayStyle.None;

				return;
			}

			CultureInfo culture = RoomText.GetCulture(_localization.CurrentLocale);
			GameSnapshot snapshot = _projection.Snapshot;
			long day = snapshot.TotalMinutes / GameCalendar.MinutesPerDay + 1;
			int minuteOfDay = (int)(snapshot.TotalMinutes % GameCalendar.MinutesPerDay);
			int hour = minuteOfDay / GameCalendar.MinutesPerHour;
			_money.text = RoomText.FormatMoney(snapshot.MoneyMinor, culture);
			long incomeMinor = _projection.Business == null ? 0 : _projection.Business.OwnedNetPerMinuteMinor;
			_income.style.display = incomeMinor > 0 ? DisplayStyle.Flex : DisplayStyle.None;
			_income.text = _localization.Get("room.per_minute", "+" + RoomText.FormatMoney(incomeMinor, culture));
			int minute = minuteOfDay % GameCalendar.MinutesPerHour;
			_year.text = _projection.World == null
				? _localization.Get("room.calendar.day")
				: _projection.World.Year.ToString(CultureInfo.InvariantCulture);
			_day.text = day.ToString(CultureInfo.InvariantCulture);
			_time.text = _localization.Get("room.calendar.time", hour, minute);
			Era = RoomEra.GetId(_projection.World?.Year);
			RoomEra.Apply(_root, Era);
			_headlineTitle.text = _localization.Get("room.paper." + Era);
			_scene.SetHour(hour);
			_section.SetPhase(_scene.Phase);
			bool hasPurchasedRug = false;
			if (_projection.Goods != null)
			{
				foreach (GoodsItemProjection item in _projection.Goods.Items)
				{
					if (item.IsOwned && item.Definition.Id.Value == "classic.goods.rug")
					{
						hasPurchasedRug = true;
						break;
					}
				}
			}

			_scene.SetLook(RoomLookBuilder.Build(_projection), hasPurchasedRug);
			_satietyRing.SetValue(snapshot.Satiety);
			_satiety.text = snapshot.Satiety.ToString("N0", culture);
			_energyRing.SetValue(snapshot.Energy);
			_energy.text = snapshot.Energy.ToString("N0", culture);
			_goal.Display(_projection, culture);

			foreach (RoomSection section in _dock.Sections)
			{
				_dock.SetBadge(section, RoomSectionMap.NeedsAttention(_projection, section));
			}

			_section.Display(_projection);
			RefreshNews();
			RefreshBusy();
		}

		private void RefreshBusy()
		{
			_section.SetBusy(IsBusy);
			_news.SetBusy(IsBusy);
		}

		private void RefreshNews()
		{
			WorldProjection world = _projection.World;
			_headline.style.display = world == null ? DisplayStyle.None : DisplayStyle.Flex;

			if (world == null)
			{
				if (CurrentSection == RoomSection.News)
				{
					ShowHome();
				}

				return;
			}

			bool hasChoice = world.Choice != null && !world.Choice.IsResolved;
			_headlineBadge.style.display = hasChoice ? DisplayStyle.Flex : DisplayStyle.None;

			if (hasChoice)
			{
				_headlineText.text = _localization.Get("room.news.choice.badge", _localization.Get(world.Choice.TitleKey));
			}
			else
			{
				_headlineText.text = _localization.Get(world.News.Count == 0 ? "room.news.quiet" : world.News[0].TitleKey);
			}

			_news.Display(world);
		}

		private void OnGoalSelected()
		{
			if (_projection != null && RoomOptionBuilder.GetPromotion(_projection) != null)
			{
				Open(RoomOptionKind.Work);
			}
			else
			{
				ProfileRequested?.Invoke();
			}
		}

		private void OnGoalStepSelected(RoomGoalStepKind kind)
		{
			switch (kind)
			{
				case RoomGoalStepKind.Xp:
					Open(RoomOptionKind.Work);

					break;
				case RoomGoalStepKind.Course:
					Open(RoomOptionKind.Course);

					break;
				case RoomGoalStepKind.PcRating:
					Open(RoomOptionKind.Part);

					break;
				case RoomGoalStepKind.Tournament:
					Open(RoomOptionKind.Tournament);

					break;
				default:
					ProfileRequested?.Invoke();

					break;
			}
		}

		private void OnSolutionRequested(RoomSection section, RoomOptionKind kind)
		{
			if (section == RoomSection.Home)
			{
				ShowHome();
			}
			else
			{
				Open(kind);
			}
		}

		private void OnMoreRequested(RoomOptionKind kind)
		{
			switch (kind)
			{
				case RoomOptionKind.Work:
				case RoomOptionKind.Course:
					StudyRequested?.Invoke();

					break;
				case RoomOptionKind.Part:
					PcRequested?.Invoke();

					break;
				default:
					CityRequested?.Invoke();

					break;
			}
		}

		private void Submit(RoomOption option)
		{
			switch (option.Kind)
			{
				case RoomOptionKind.Deposit:
				case RoomOptionKind.Withdraw:
					SubmitTransfer(option);

					return;
				case RoomOptionKind.Housing:
					bool isPurchase = option.MoneyDeltaMinor < 0;
					PropertyRequested?.Invoke(new PropertyPanelAction(
						isPurchase ? PropertyPanelActionType.PurchaseHousing : PropertyPanelActionType.ChangeHousing,
						option.Id));

					return;
				case RoomOptionKind.HousingSale:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.SellHousing, option.Id));

					return;
				case RoomOptionKind.Transport:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.PurchaseTransport, option.Id));

					return;
				case RoomOptionKind.TransportSale:
					PropertyRequested?.Invoke(new PropertyPanelAction(PropertyPanelActionType.SellTransport, option.Id));

					return;
				case RoomOptionKind.Business:
					BusinessRequested?.Invoke(new BusinessPanelAction(BusinessPanelActionType.Purchase, option.Id));

					return;
				case RoomOptionKind.BusinessUpgrade:
					BusinessRequested?.Invoke(new BusinessPanelAction(BusinessPanelActionType.Upgrade, option.Id));

					return;
				case RoomOptionKind.Tournament:
					TournamentRequested?.Invoke();

					return;
				case RoomOptionKind.Promotion:
					PromotionSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Gig:
					GigSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Course:
					CourseStudySubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.CourseBuy:
					CoursePurchaseSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Part:
					PartPurchaseSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Software:
					SoftwarePurchaseSubmitted?.Invoke(option.Id);

					return;
				case RoomOptionKind.Goods:
					GoodsPurchaseSubmitted?.Invoke(option.Id);

					return;
			}

			PerformActionCommand command = new PerformActionCommand(option.Id, option.DurationMinutes, Guid.NewGuid());
			_operationId = command.OperationId;
			RefreshBusy();

			try
			{
				ActionSubmitted?.Invoke(command);
			}
			catch
			{
				SetBusy(command.OperationId, false);

				throw;
			}
		}

		private void SubmitTransfer(RoomOption option)
		{
			BankTransferDirection direction = option.Kind == RoomOptionKind.Deposit
				? BankTransferDirection.Deposit
				: BankTransferDirection.Withdraw;
			bool isAll = option.NameKey != "room.bank.put";
			BankTransferCommand command = isAll
				? BankTransferCommand.TransferAll(direction, Guid.NewGuid())
				: new BankTransferCommand(direction, Math.Abs(option.MoneyDeltaMinor).ToString(CultureInfo.InvariantCulture), Guid.NewGuid());
			BankTransferSubmitted?.Invoke(command);
		}

		private void UpdateInsets()
		{
			float height = _root.resolvedStyle.height;
			float top = _bottom.layout.yMin;

			if (_bottom.layout.height > 0f && height > top)
			{
				_scene.SetInsets(TopInset + _safeTop, height - top + BottomGap);
			}
		}

		private NeedRingView AddNeed(
			VisualElement parent,
			string name,
			string icon,
			RoomOptionKind kind,
			out Label value)
		{
			Button need = RoomElements.CreateButton(parent, name, "room-need", () => Open(kind));
			NeedRingView ring = new NeedRingView(icon);
			RoomElements.AddIcon(ring, icon);
			need.Add(ring);
			value = RoomElements.CreateLabel(need, name + "-value", "room-need-value");

			return ring;
		}
	}
}
