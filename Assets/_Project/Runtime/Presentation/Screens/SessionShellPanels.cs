using System;
using RD.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class SessionShellPanels : IDisposable
	{
		private readonly FinanceHubView _financeHub;
		private readonly BankSummaryPanelView _bankSummary;
		private readonly FinancialJournalPanelView _financialJournal;
		private readonly ScrollView[] _pageScrollViews;

		public SessionShellPanels(VisualElement root, VisualElement layoutRoot, ILocalizationService localization)
		{
			if (root == null)
			{
				throw new ArgumentNullException(nameof(root));
			}

			if (layoutRoot == null)
			{
				throw new ArgumentNullException(nameof(layoutRoot));
			}

			if (localization == null)
			{
				throw new ArgumentNullException(nameof(localization));
			}

			ProfileScroll = AddPageScroll(root, "profile");
			Profile = new ProfilePanelView(ProfileScroll, localization);
			ScrollView financeScroll = AddPageScroll(root, "finance");
			_financeHub = new FinanceHubView(financeScroll, localization);
			_bankSummary = new BankSummaryPanelView(_financeHub.OverviewContent, localization);
			Business = new BusinessPanelView(_financeHub.BusinessContent, localization, layoutRoot);
			Property = new PropertyPanelView(_financeHub.PropertyContent, localization, layoutRoot);
			_financialJournal = new FinancialJournalPanelView(_financeHub.JournalContent, localization);
			ScrollView pcScroll = AddPageScroll(root, "pc");
			PcEquipment = new PcEquipmentPanelView(pcScroll, layoutRoot, localization);
			ScrollView softwareScroll = AddPageScroll(root, "software");
			Software = new SoftwarePanelView(softwareScroll, localization);
			CareerScroll = AddPageScroll(root, "career");
			Learning = new LearningPanelView(CareerScroll, localization);
			CareerWork = new CareerWorkPanelView(CareerScroll, localization);
			Tournament = new TournamentPanelView(CareerScroll, localization);
			ActionCards = new ActionCardListView(CareerScroll, localization);
			ScrollView lifeScroll = AddPageScroll(root, "life");
			LifeRecovery = new LifeRecoveryPanelView(lifeScroll, localization);
			_pageScrollViews = new ScrollView[] { ProfileScroll, financeScroll, pcScroll, softwareScroll, CareerScroll, lifeScroll };
			Room = new RoomView(localization);
			Room.PropertyRequested += Property.Request;
			Room.BusinessRequested += Business.Request;
		}

		public ScrollView ProfileScroll { get; }

		public ScrollView CareerScroll { get; }

		public RoomView Room { get; }

		public ProfilePanelView Profile { get; }

		public PcEquipmentPanelView PcEquipment { get; }

		public SoftwarePanelView Software { get; }

		public CareerWorkPanelView CareerWork { get; }

		public LearningPanelView Learning { get; }

		public TournamentPanelView Tournament { get; }

		public ActionCardListView ActionCards { get; }

		public LifeRecoveryPanelView LifeRecovery { get; }

		public BusinessPanelView Business { get; }

		public PropertyPanelView Property { get; }

		public void Display(GameSessionProjection projection)
		{
			if (projection.PcEquipment == null)
			{
				PcEquipment.Clear();
			}
			else
			{
				PcEquipment.Display(projection.PcEquipment);
			}

			if (projection.Software == null)
			{
				Software.Clear();
			}
			else
			{
				Software.Display(projection.Software);
			}

			if (projection.Learning == null)
			{
				Learning.Clear();
			}
			else
			{
				Learning.Display(projection.Learning);
			}

			if (projection.FoodRest == null)
			{
				LifeRecovery.Clear();
			}
			else
			{
				LifeRecovery.Display(projection.FoodRest);
			}

			CareerWork.Display(projection.CareerWork);

			if (projection.Tournaments == null)
			{
				Tournament.Clear();
			}
			else
			{
				Tournament.Display(projection.Tournaments, projection.SessionId);
			}

			DisplayFinance(projection);
			ActionCards.Display(projection);
		}

		public void ShowBalance(long moneyMinor)
		{
			Profile.ShowBalance(moneyMinor);
			Room.ShowBalance(moneyMinor);
			_financeHub.ShowBalance(moneyMinor);
			_bankSummary.ShowBalance(moneyMinor);
		}

		public void Clear()
		{
			Room.Clear();
			Profile.Clear();
			PcEquipment.Clear();
			Software.Clear();
			CareerWork.Clear();
			Learning.Clear();
			Tournament.Clear();
			LifeRecovery.Clear();
			_financeHub.Clear();
			_bankSummary.Clear();
			Business.Clear();
			Property.Clear();
			_financialJournal.Clear();
			ActionCards.Clear();
		}

		public void ResetPages()
		{
			foreach (ScrollView scrollView in _pageScrollViews)
			{
				scrollView.scrollOffset = Vector2.zero;
			}

			CareerWork.Clear();
			Learning.Clear();
		}

		public void SetLocale(string locale)
		{
			Profile.SetLocale(locale);
			PcEquipment.SetLocale(locale);
			Software.SetLocale(locale);
			CareerWork.SetLocale(locale);
			Learning.SetLocale(locale);
			Tournament.RefreshLocalizedText();
			LifeRecovery.SetLocale(locale);
			_financeHub.SetLocale(locale);
			_bankSummary.SetLocale(locale);
			Business.SetLocale(locale);
			Property.SetLocale(locale);
			_financialJournal.SetLocale(locale);
		}

		public void RefreshLocalizedText()
		{
			Room.RefreshLocalizedText();
			Profile.RefreshLocalizedText();
			PcEquipment.RefreshLocalizedText();
			Software.RefreshLocalizedText();
			CareerWork.RefreshLocalizedText();
			Learning.RefreshLocalizedText();
			Tournament.RefreshLocalizedText();
			LifeRecovery.RefreshLocalizedText();
			_financeHub.RefreshLocalizedText();
			_bankSummary.RefreshLocalizedText();
			Business.RefreshLocalizedText();
			Property.RefreshLocalizedText();
			_financialJournal.RefreshLocalizedText();
		}

		public void Dispose()
		{
			Room.Dispose();
			ActionCards.Clear();
			PcEquipment.Dispose();
			Software.Dispose();
			Learning.Dispose();
			CareerWork.Dispose();
			Tournament.Dispose();
			LifeRecovery.Dispose();
			_bankSummary.Clear();
			Business.Dispose();
			Property.Dispose();
			_financialJournal.Clear();
		}

		private static ScrollView AddPageScroll(VisualElement root, string elementId)
		{
			string scrollName = "shell-" + elementId + "-scroll";
			VisualElement page = SessionShellElements.Require<VisualElement>(root, SessionShellView.TabPagePrefix + elementId);
			ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
			scroll.name = scrollName;
			scroll.AddToClassList(scrollName);
			page.Add(scroll);

			return scroll;
		}

		private void DisplayFinance(GameSessionProjection projection)
		{
			_financeHub.Display(projection);
			_bankSummary.Display(projection.Bank);

			if (projection.Business == null)
			{
				Business.Clear();
			}
			else
			{
				Business.Display(projection.Business);
			}

			if (projection.Property == null)
			{
				Property.Clear();
			}
			else
			{
				Property.Display(projection.Property);
			}

			_financialJournal.Display(projection.Snapshot.FinancialJournal);
		}
	}
}
