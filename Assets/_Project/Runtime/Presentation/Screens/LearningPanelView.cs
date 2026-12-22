using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class LearningPanelView : IDisposable
	{
		public const string RootName = "learning-panel";
		public const string EducationListName = "learning-education-list";
		public const string CourseListName = "learning-course-list";
		public const string PurchasedFilterName = "learning-filter-purchased";
		public const string AvailableFilterName = "learning-filter-available";
		public const string EducationCardPrefix = "learning-education-";
		public const string CourseCardPrefix = "learning-course-";
		public const string PurchaseButtonPrefix = "learning-purchase-";
		public const string StudyButtonPrefix = "learning-study-";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly VisualElement _educationList;
		private readonly VisualElement _courseList;
		private readonly Button _purchasedFilter;
		private readonly Button _availableFilter;
		private readonly Dictionary<string, string> _courseFeedback = new Dictionary<string, string>();
		private LearningProjection _projection;
		private string _locale = "en";
		private bool _showPurchasedCourses;
		private bool _commandsBusy;
		private bool _disposed;

		public LearningPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("learning-panel");

			VisualElement educationSection = CreateSection("learning-education-section");
			Label educationTitle = CreateLabel("learning-education-title", "text-title");
			_educationList = new VisualElement();
			_educationList.name = EducationListName;
			_educationList.AddToClassList("learning-education-list");
			educationSection.Add(educationTitle);
			educationSection.Add(_educationList);
			_root.Add(educationSection);

			VisualElement courseSection = CreateSection("learning-courses-section");
			Label courseTitle = CreateLabel("learning-courses-title", "text-title");
			VisualElement filterRow = new VisualElement();
			filterRow.name = "learning-filter-row";
			filterRow.AddToClassList("learning-filter-row");
			_purchasedFilter = CreateFilter(PurchasedFilterName);
			_availableFilter = CreateFilter(AvailableFilterName);
			_purchasedFilter.clicked += OnPurchasedFilterClicked;
			_availableFilter.clicked += OnAvailableFilterClicked;
			filterRow.Add(_purchasedFilter);
			filterRow.Add(_availableFilter);
			_courseList = new VisualElement();
			_courseList.name = CourseListName;
			_courseList.AddToClassList("learning-course-list");
			courseSection.Add(courseTitle);
			courseSection.Add(filterRow);
			courseSection.Add(_courseList);
			_root.Add(courseSection);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<ContentId> PurchaseSubmitted;

		public event Action<ContentId> StudySubmitted;

		public void Display(LearningProjection projection)
		{
			_projection = projection ?? throw new ArgumentNullException(nameof(projection));
			RefreshContent();
		}

		public bool ScrollToCourse(ContentId courseId)
		{
			if (_disposed || _projection == null || !courseId.IsValid)
			{
				return false;
			}

			LearningCourseProjection targetCourse = null;

			foreach (LearningCourseProjection course in _projection.Courses)
			{
				if (course.Id == courseId)
				{
					targetCourse = course;

					break;
				}
			}

			if (targetCourse == null)
			{
				return false;
			}

			if (targetCourse.IsPurchased != _showPurchasedCourses)
			{
				_showPurchasedCourses = targetCourse.IsPurchased;
				RefreshContent();
			}

			VisualElement courseCard = _courseList.Q<VisualElement>(CourseCardPrefix + courseId.Value);

			if (courseCard == null)
			{
				return false;
			}

			ScrollView careerScroll = _root.parent as ScrollView;

			if (careerScroll != null)
			{
				careerScroll.ScrollTo(courseCard);
			}

			return true;
		}

		public void Clear()
		{
			_projection = null;
			_showPurchasedCourses = false;
			_commandsBusy = false;
			_courseFeedback.Clear();
			RefreshContent();
		}

		public void SetCommandsBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_commandsBusy = busy;
			RefreshContent();
		}

		public void ShowCommandResult(ContentId courseId, CommandResult result)
		{
			if (result.Succeeded)
			{
				_courseFeedback.Remove(courseId.Value);
			}
			else if (result.Failure != RequirementFailure.None)
			{
				_courseFeedback[courseId.Value] = ActionCardView.GetFailureKey(result.Failure);
			}
			else
			{
				_courseFeedback[courseId.Value] = GetFailureKey(result.Status);
			}

			RefreshContent();
		}

		public void ShowCommandError(ContentId courseId)
		{
			_courseFeedback[courseId.Value] = "action.result.failed";
			RefreshContent();
		}

		public void RefreshLocalizedText()
		{
			RefreshContent();
		}

		public void SetLocale(string locale)
		{
			_locale = string.IsNullOrWhiteSpace(locale) ? "en" : locale;
			RefreshContent();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_purchasedFilter.clicked -= OnPurchasedFilterClicked;
			_availableFilter.clicked -= OnAvailableFilterClicked;
			PurchaseSubmitted = null;
			StudySubmitted = null;
			_root.RemoveFromHierarchy();
		}

		private static VisualElement CreateSection(string name)
		{
			VisualElement section = new VisualElement();
			section.name = name;
			section.AddToClassList("learning-section");
			section.AddToClassList("layout-column");

			return section;
		}

		private static Label CreateLabel(string name, string styleClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList(styleClass);

			return label;
		}

		private static Button CreateFilter(string name)
		{
			Button button = new Button();
			button.name = name;
			button.AddToClassList("button");
			button.AddToClassList("button-secondary");
			button.AddToClassList("learning-filter");

			return button;
		}

		private static CultureInfo GetCulture(string locale)
		{
			switch (locale)
			{
				case "uk":
					return CultureInfo.GetCultureInfo("uk-UA");
				case "ru":
					return CultureInfo.GetCultureInfo("ru-RU");
				default:
					return CultureInfo.GetCultureInfo("en-US");
			}
		}

		private static string FormatMoney(long cents, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return (cents / 100m).ToString("C2", numberFormat);
		}

		private static string GetFailureKey(CommandStatus status)
		{
			switch (status)
			{
				case CommandStatus.InsufficientFunds:
					return "learning.course.status.insufficient-funds";
				case CommandStatus.CourseAlreadyOwned:
					return "learning.course.status.already-purchased";
				case CommandStatus.CourseAlreadyComplete:
					return "learning.course.status.completed";
				case CommandStatus.CourseNotOwned:
					return "learning.course.status.not-purchased";
				case CommandStatus.Busy:
					return "action.result.busy";
				default:
					return "action.result.failed";
			}
		}

		private void RefreshContent()
		{
			_root.Q<Label>("learning-education-title").text = _localization.Get("learning.panel.education.title");
			_root.Q<Label>("learning-courses-title").text = _localization.Get("learning.panel.courses.title");
			_purchasedFilter.text = _localization.Get("learning.panel.filter.purchased");
			_availableFilter.text = _localization.Get("learning.panel.filter.available");
			_purchasedFilter.EnableInClassList("learning-filter--selected", _showPurchasedCourses);
			_availableFilter.EnableInClassList("learning-filter--selected", !_showPurchasedCourses);
			_purchasedFilter.SetEnabled(_projection != null && !_disposed);
			_availableFilter.SetEnabled(_projection != null && !_disposed);
			RefreshEducationList();
			RefreshCourseList();
		}

		private void RefreshEducationList()
		{
			_educationList.Clear();

			if (_projection == null)
			{
				Label unavailable = CreateLabel("learning-education-unavailable", "text-secondary");
				unavailable.text = _localization.Get("profile.value.unavailable");
				_educationList.Add(unavailable);

				return;
			}

			CultureInfo culture = GetCulture(_locale);

			foreach (EducationLevelProjection education in _projection.EducationLevels)
			{
				VisualElement card = new VisualElement();
				card.name = EducationCardPrefix + education.Id.Value;
				card.AddToClassList("learning-education-card");
				SharedUiComponents.AddCardBanner(card, "education");
				card.AddToClassList("education-level-" + education.Level.ToString(CultureInfo.InvariantCulture));
				card.AddToClassList("layout-column");

				Label name = CreateLabel(card.name + "-name", "text-primary");
				name.text = _localization.Get(education.NameKey);
				name.AddToClassList("education-heading");
				card.Add(name);

				Label level = CreateLabel(card.name + "-level", "education-level");
				level.text = _localization.Get("learning.education.level", education.Level.ToString("N0", culture));
				card.Add(level);

				Label summary = CreateLabel(card.name + "-summary", "education-summary");
				summary.text = _localization.Get("learning.education.summary",
					FormatMoney(education.CostMinor, culture), education.DurationMinutes.ToString("N0", culture));
				card.Add(summary);

				Label reward = CreateLabel(card.name + "-reward", "education-reward");
				reward.text = _localization.Get("learning.education.xp", education.RewardXp.ToString("N0", culture));
				card.Add(reward);

				Label requirement = CreateLabel(card.name + "-status", "education-requirement");
				requirement.text = education.IsStarting
					? _localization.Get("learning.education.starting")
					: _localization.Get("learning.education.prerequisite", _localization.Get(education.PrerequisiteNameKey));
				card.Add(requirement);

				if (education.Level >= 1 && education.Level <= 4)
				{
					AddEducationDetails(card, education.Level);
				}

				_educationList.Add(card);
			}
		}

		private void AddEducationDetails(VisualElement card, int level)
		{
			Label description = CreateLabel(card.name + "-description", "education-description");
			description.text = _localization.Get("learning.education.description." + level.ToString(CultureInfo.InvariantCulture));
			description.style.display = DisplayStyle.None;
			card.Add(description);

			Button details = new Button();
			details.name = card.name + "-details";
			details.AddToClassList("button");
			details.AddToClassList("education-details");
			details.text = _localization.Get("learning.education.details");
			details.clicked += () =>
			{
				bool expand = description.style.display.value == DisplayStyle.None;
				description.style.display = expand ? DisplayStyle.Flex : DisplayStyle.None;
				details.text = _localization.Get(expand ? "learning.education.collapse" : "learning.education.details");
			};
			card.Add(details);
		}

		private void RefreshCourseList()
		{
			_courseList.Clear();

			if (_projection == null)
			{
				Label unavailable = CreateLabel("learning-course-unavailable", "text-secondary");
				unavailable.text = _localization.Get("profile.value.unavailable");
				_courseList.Add(unavailable);

				return;
			}

			CultureInfo culture = GetCulture(_locale);

			foreach (LearningCourseProjection course in _projection.Courses)
			{
				if (course.IsPurchased != _showPurchasedCourses)
				{
					continue;
				}

				_courseList.Add(CreateCourseCard(course, culture));
			}

			if (_courseList.childCount == 0)
			{
				Label empty = CreateLabel("learning-course-empty", "text-secondary");
				empty.text = _localization.Get(_showPurchasedCourses
					? "learning.panel.empty.purchased"
					: "learning.panel.empty.available");
				_courseList.Add(empty);
			}
		}

		private VisualElement CreateCourseCard(LearningCourseProjection course, CultureInfo culture)
		{
			VisualElement card = new VisualElement();
			card.name = CourseCardPrefix + course.Id.Value;
			card.AddToClassList("learning-course-card");
			SharedUiComponents.AddCardBanner(card, "course");
			card.AddToClassList("layout-column");

			Label name = CreateLabel(card.name + "-name", "text-title");
			name.text = _localization.Get(course.NameKey);
			Label status = CreateLabel(card.name + "-status", "text-secondary");
			status.text = GetCourseStatus(course);
			Label price = CreateLabel(card.name + "-price", "text-secondary");
			price.text = _localization.Get("learning.course.price", FormatMoney(course.CostMinor, culture));
			Label duration = CreateLabel(card.name + "-duration", "text-secondary");
			duration.text = _localization.Get("learning.course.duration", course.DurationMinutes.ToString("N0", culture));
			Label reward = CreateLabel(card.name + "-reward", "text-secondary");
			reward.text = _localization.Get("learning.course.reward", course.RewardXp.ToString("N0", culture));
			card.Add(name);
			card.Add(status);
			card.Add(price);
			card.Add(duration);
			card.Add(reward);

			if (!string.IsNullOrWhiteSpace(course.PrerequisiteNameKey))
			{
				Label prerequisite = CreateLabel(card.name + "-prerequisite", "text-secondary");
				prerequisite.text = _localization.Get(
					"learning.course.prerequisite",
					_localization.Get(course.PrerequisiteNameKey));
				card.Add(prerequisite);
			}

			if (course.RequiredRankNameKeys.Count == 0)
			{
				Label noRank = CreateLabel(card.name + "-required-rank-empty", "text-secondary");
				noRank.text = _localization.Get("learning.course.no-required-ranks");
				card.Add(noRank);
			}
			else
			{
				foreach (string rankNameKey in course.RequiredRankNameKeys)
				{
					Label requiredRank = CreateLabel(card.name + "-required-rank-" + card.childCount, "text-secondary");
					requiredRank.text = _localization.Get("learning.course.required-rank", _localization.Get(rankNameKey));
					card.Add(requiredRank);
				}
			}

			int studiedMinutes = course.DurationMinutes - course.RemainingMinutes;
			Label progressLabel = CreateLabel(card.name + "-progress-label", "text-secondary");
			progressLabel.text = _localization.Get(
				"learning.course.progress",
				studiedMinutes.ToString("N0", culture),
				course.DurationMinutes.ToString("N0", culture));
			ProgressBar progress = new ProgressBar();
			progress.name = card.name + "-progress";
			progress.lowValue = 0;
			progress.highValue = Math.Max(course.DurationMinutes, 1);
			progress.value = studiedMinutes;
			progress.AddToClassList("learning-course-progress");
			card.Add(progressLabel);
			card.Add(progress);

			if (_courseFeedback.TryGetValue(course.Id.Value, out string feedbackKey))
			{
				Label feedback = CreateLabel(card.name + "-feedback", "text-warning");
				feedback.text = _localization.Get(feedbackKey);
				card.Add(feedback);
			}

			Button action = new Button();
			action.AddToClassList("button");
			action.AddToClassList("button-secondary");
			action.AddToClassList("learning-course-action");

			if (course.IsCompleted)
			{
				action.name = StudyButtonPrefix + course.Id.Value;
				action.text = _localization.Get("learning.course.action.completed");
				action.SetEnabled(false);
			}
			else if (course.IsPurchased)
			{
				action.name = StudyButtonPrefix + course.Id.Value;
				action.text = _localization.Get(_commandsBusy
					? "learning.course.action.busy"
					: "learning.course.action.continue");
				action.SetEnabled(!_commandsBusy && course.CanStudy);
				action.clicked += () => OnStudyClicked(course.Id);
			}
			else
			{
				action.name = PurchaseButtonPrefix + course.Id.Value;
				action.text = _localization.Get(course.CanPurchase
					? "learning.course.action.purchase"
				: "learning.course.action.unaffordable");
				action.SetEnabled(!_commandsBusy && course.CanPurchase);
				action.clicked += () => OnPurchaseClicked(course.Id);
			}

			card.Add(action);
			SharedUiComponents.ArrangeAsRow(card);

			return card;
		}

		private string GetCourseStatus(LearningCourseProjection course)
		{
			if (course.IsCompleted)
			{
				return _localization.Get("learning.course.status.completed");
			}

			if (course.IsPurchased)
			{
				return _localization.Get("learning.course.status.in-progress");
			}

			return _localization.Get(course.CanPurchase
				? "learning.course.status.available"
				: "learning.course.status.insufficient-funds");
		}

		private void OnPurchasedFilterClicked()
		{
			if (_disposed || _projection == null)
			{
				return;
			}

			_showPurchasedCourses = true;
			RefreshCourseList();
			RefreshFilterState();
		}

		private void OnAvailableFilterClicked()
		{
			if (_disposed || _projection == null)
			{
				return;
			}

			_showPurchasedCourses = false;
			RefreshCourseList();
			RefreshFilterState();
		}

		private void OnPurchaseClicked(ContentId courseId)
		{
			if (!_disposed && !_commandsBusy)
			{
				PurchaseSubmitted?.Invoke(courseId);
			}
		}

		private void OnStudyClicked(ContentId courseId)
		{
			if (!_disposed && !_commandsBusy)
			{
				StudySubmitted?.Invoke(courseId);
			}
		}

		private void RefreshFilterState()
		{
			_purchasedFilter.EnableInClassList("learning-filter--selected", _showPurchasedCourses);
			_availableFilter.EnableInClassList("learning-filter--selected", !_showPurchasedCourses);
		}
	}
}