using System;
using System.Collections.Generic;
using System.Globalization;
using RD.Localization;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class TournamentPanelView : IDisposable
	{
		public const string RootName = "tournament-panel";
		public const string TitleName = "tournament-title";
		public const string TournamentListName = "tournament-list";
		public const string TournamentCardPrefix = "tournament-card-";
		public const string RewardButtonPrefix = "tournament-reward-";
		public const string PracticeButtonPrefix = "tournament-practice-";
		public const string QuestionSectionName = "tournament-question-section";
		public const string ProgressName = "tournament-question-progress";
		public const string QuestionName = "tournament-question";
		public const string AnswerButtonPrefix = "tournament-answer-";
		public const string NextButtonName = "tournament-next";
		public const string CancelButtonName = "tournament-cancel";
		public const string ResultSectionName = "tournament-result-section";
		public const string ResultName = "tournament-result";
		public const string RewardResultName = "tournament-result-reward";
		public const string ResultBackButtonName = "tournament-result-back";
		public const string SelectedAnswerClass = "tournament-answer--selected";

		private readonly ILocalizationService _localization;
		private readonly VisualElement _root;
		private readonly VisualElement _tournamentList;
		private readonly VisualElement _questionSection;
		private readonly Label _progress;
		private readonly Label _question;
		private readonly Button[] _answerButtons = new Button[3];
		private readonly Button _nextButton;
		private readonly Button _cancelButton;
		private readonly VisualElement _resultSection;
		private readonly Label _result;
		private readonly Label _rewardResult;
		private readonly Button _resultBackButton;
		private readonly List<TournamentAnswer> _answers = new List<TournamentAnswer>();
		private TournamentProjection _projection;
		private TournamentCardProjection _activeTournament;
		private TournamentPlayResult? _playResult;
		private Guid _sessionId;
		private int _questionIndex;
		private int _selectedOptionIndex = -1;
		private bool _isPractice;
		private bool _isSubmitting;
		private string _resultFeedbackKey;
		private bool _disposed;

		public TournamentPanelView(VisualElement parent, ILocalizationService localization)
		{
			if (parent == null)
			{
				throw new ArgumentNullException(nameof(parent));
			}

			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
			_root = new VisualElement();
			_root.name = RootName;
			_root.AddToClassList("tournament-panel");
			VisualElement section = CreateSection("tournament-section");
			Label title = CreateLabel(TitleName, "text-title");
			_tournamentList = new VisualElement();
			_tournamentList.name = TournamentListName;
			_tournamentList.AddToClassList("tournament-list");
			section.Add(title);
			section.Add(_tournamentList);
			_root.Add(section);

			_questionSection = CreateSection(QuestionSectionName);
			_progress = CreateLabel(ProgressName, "text-secondary");
			_progress.AddToClassList("tournament-detail");
			_question = CreateLabel(QuestionName, "text-title");
			_question.AddToClassList("tournament-question");
			_questionSection.Add(_progress);
			_questionSection.Add(_question);

			for (int index = 0; index < _answerButtons.Length; index++)
			{
				int optionIndex = index;
				Button answerButton = new Button(() => SelectAnswer(optionIndex));
				answerButton.name = AnswerButtonPrefix + index.ToString(CultureInfo.InvariantCulture);
				answerButton.AddToClassList("button");
				answerButton.AddToClassList("button-secondary");
				answerButton.AddToClassList("tournament-answer");
				_answerButtons[index] = answerButton;
				_questionSection.Add(answerButton);
			}

			_nextButton = new Button(AdvanceQuestion);
			_nextButton.name = NextButtonName;
			_nextButton.AddToClassList("button");
			_nextButton.AddToClassList("tournament-next");
			_questionSection.Add(_nextButton);
			_cancelButton = new Button(CancelAttempt);
			_cancelButton.name = CancelButtonName;
			_cancelButton.AddToClassList("button");
			_cancelButton.AddToClassList("button-secondary");
			_cancelButton.AddToClassList("tournament-cancel");
			_questionSection.Add(_cancelButton);
			_root.Add(_questionSection);

			_resultSection = CreateSection(ResultSectionName);
			_result = CreateLabel(ResultName, "text-title");
			_rewardResult = CreateLabel(RewardResultName, "text-secondary");
			_resultSection.Add(_result);
			_resultSection.Add(_rewardResult);
			_resultBackButton = new Button(CancelAttempt);
			_resultBackButton.name = ResultBackButtonName;
			_resultBackButton.AddToClassList("button");
			_resultBackButton.AddToClassList("button-secondary");
			_resultBackButton.AddToClassList("tournament-result-back");
			_resultSection.Add(_resultBackButton);
			_root.Add(_resultSection);
			parent.Add(_root);

			RefreshLocalizedText();
			Clear();
		}

		public event Action<TournamentPlayCommand> PlaySubmitted;

		public void Display(TournamentProjection projection, Guid sessionId)
		{
			if (projection == null)
			{
				throw new ArgumentNullException(nameof(projection));
			}

			if (sessionId == Guid.Empty)
			{
				throw new ArgumentException("A tournament projection requires an active session id", nameof(sessionId));
			}

			if (_sessionId != sessionId)
			{
				ResetAttempt();
				_resultFeedbackKey = null;
				_sessionId = sessionId;
			}

			_projection = projection;
			RefreshContent();
		}

		public void Clear()
		{
			_projection = null;
			_sessionId = Guid.Empty;
			_resultFeedbackKey = null;
			_isSubmitting = false;
			ResetAttempt();
			RefreshContent();
		}

		public void SetCommandBusy(bool busy)
		{
			if (_disposed)
			{
				return;
			}

			_isSubmitting = busy;
			RefreshContent();
		}

		public void ShowCommandResult(TournamentPlayResult result, bool isPractice)
		{
			if (_disposed)
			{
				return;
			}

			_playResult = result;
			_isPractice = isPractice;
			_isSubmitting = false;
			_activeTournament = null;
			_answers.Clear();
			_questionIndex = 0;
			_selectedOptionIndex = -1;
			_resultFeedbackKey = null;
			RefreshContent();
		}

		public void ShowCommandError()
		{
			if (_disposed)
			{
				return;
			}

			_activeTournament = null;
			_answers.Clear();
			_playResult = null;
			_isSubmitting = false;
			_resultFeedbackKey = "tournament.result.failed";
			RefreshContent();
		}

		public void RefreshLocalizedText()
		{
			_root.Q<Label>(TitleName).text = _localization.Get("tournament.title");
			_nextButton.text = _localization.Get("tournament.next");
			_cancelButton.text = _localization.Get("tournament.cancel");
			_resultBackButton.text = _localization.Get("tournament.result.back");
			RefreshContent();
		}

		public void CancelUnsubmittedAttempt()
		{
			if (_isSubmitting)
			{
				return;
			}

			CancelAttempt();
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			PlaySubmitted = null;
			_root.RemoveFromHierarchy();
		}

		private static VisualElement CreateSection(string name)
		{
			VisualElement section = new VisualElement();
			section.name = name;
			section.AddToClassList("tournament-section");

			return section;
		}

		private static Label CreateLabel(string name, string textClass)
		{
			Label label = new Label();
			label.name = name;
			label.AddToClassList("text-primary");
			label.AddToClassList(textClass);

			return label;
		}

		private void RefreshContent()
		{
			if (_disposed)
			{
				return;
			}

			bool showQuestion = _activeTournament != null;
			bool showResult = _playResult.HasValue || !string.IsNullOrEmpty(_resultFeedbackKey);
			_tournamentList.parent.style.display = showQuestion || showResult ? DisplayStyle.None : DisplayStyle.Flex;
			_questionSection.style.display = showQuestion ? DisplayStyle.Flex : DisplayStyle.None;
			_resultSection.style.display = showResult ? DisplayStyle.Flex : DisplayStyle.None;
			RefreshTournamentCards();

			if (showQuestion)
			{
				RefreshQuestion();
			}

			if (showResult)
			{
				RefreshResult();
			}
		}

		private void RefreshTournamentCards()
		{
			_tournamentList.Clear();

			if (_projection == null)
			{
				return;
			}

			CultureInfo culture = GetCulture(_localization.CurrentLocale);

			foreach (TournamentCardProjection tournament in _projection.Tournaments)
			{
				VisualElement card = new VisualElement();
				card.name = TournamentCardPrefix + tournament.Id.Value;
				card.AddToClassList("tournament-card");
				SharedUiComponents.AddCardBanner(card, "tournament");
				Label title = CreateLabel(card.name + "-title", "text-title");
				title.text = _localization.Get(tournament.NameKey);
				Label details = CreateLabel(card.name + "-details", "text-secondary");
				details.AddToClassList("tournament-detail");
				details.text = _localization.Get(
					"tournament.details",
					tournament.RequiredXp.ToString("N0", culture),
					FormatMoney(tournament.RewardMinor, culture),
					tournament.RewardXp.ToString("N0", culture));
				Label availability = CreateLabel(card.name + "-availability", "text-secondary");
				availability.AddToClassList("tournament-availability");
				availability.text = GetAvailabilityText(tournament, culture);
				Button rewardButton = new Button(() => StartAttempt(tournament, false));
				rewardButton.name = RewardButtonPrefix + tournament.Id.Value;
				rewardButton.AddToClassList("button");
				rewardButton.AddToClassList("tournament-action");
				rewardButton.text = _localization.Get("tournament.play.reward");
				rewardButton.SetEnabled(tournament.CanPlayForReward && !_isSubmitting);
				Button practiceButton = new Button(() => StartAttempt(tournament, true));
				practiceButton.name = PracticeButtonPrefix + tournament.Id.Value;
				practiceButton.AddToClassList("button");
				practiceButton.AddToClassList("button-secondary");
				practiceButton.AddToClassList("tournament-action");
				practiceButton.text = _localization.Get("tournament.play.practice");
				practiceButton.SetEnabled(tournament.CanPractice && !_isSubmitting);
				card.Add(title);
				card.Add(details);
				card.Add(availability);
				card.Add(rewardButton);
				card.Add(practiceButton);
				_tournamentList.Add(card);
			}
		}

		private string GetAvailabilityText(TournamentCardProjection tournament, CultureInfo culture)
		{
			switch (tournament.LockReason)
			{
				case TournamentLockReason.RequiredXp:
					return _localization.Get("tournament.lock.xp", tournament.RequiredXp.ToString("N0", culture));
				case TournamentLockReason.Cooldown:
					return _localization.Get("tournament.lock.cooldown", FormatRemaining(tournament.CooldownRemainingMinutes, culture));
				case TournamentLockReason.WinLimit:
					return _localization.Get("tournament.lock.win-limit");
				default:
					return _localization.Get("tournament.lock.ready");
			}
		}

		private void StartAttempt(TournamentCardProjection tournament, bool isPractice)
		{
			if (_disposed || _isSubmitting || !tournament.CanPractice || (!isPractice && !tournament.CanPlayForReward))
			{
				return;
			}

			_activeTournament = tournament;
			_isPractice = isPractice;
			_answers.Clear();
			_questionIndex = 0;
			_selectedOptionIndex = -1;
			_playResult = null;
			_resultFeedbackKey = null;
			RefreshContent();
		}

		private void SelectAnswer(int optionIndex)
		{
			if (_activeTournament == null || _isSubmitting || optionIndex < 0 || optionIndex >= _answerButtons.Length)
			{
				return;
			}

			_selectedOptionIndex = optionIndex;
			RefreshQuestion();
		}

		private void AdvanceQuestion()
		{
			if (_activeTournament == null || _isSubmitting || _selectedOptionIndex < 0)
			{
				return;
			}

			TournamentQuestionProjection question = _activeTournament.Questions[_questionIndex];
			_answers.Add(new TournamentAnswer(question.QuestionId, _selectedOptionIndex));

			if (_answers.Count == _activeTournament.QuestionCount)
			{
				SubmitAttempt();

				return;
			}

			_questionIndex++;
			_selectedOptionIndex = -1;
			RefreshContent();
		}

		private void SubmitAttempt()
		{
			if (_activeTournament == null || _isSubmitting)
			{
				return;
			}

			_isSubmitting = true;
			TournamentPlayCommand command = new TournamentPlayCommand(
				_activeTournament.Id,
				_answers,
				Guid.NewGuid(),
				_isPractice);
			RefreshContent();

			if (PlaySubmitted == null)
			{
				_isSubmitting = false;
				ShowCommandError();

				return;
			}

			PlaySubmitted.Invoke(command);
		}

		private void RefreshQuestion()
		{
			if (_activeTournament == null || _activeTournament.Questions.Count <= _questionIndex)
			{
				return;
			}

			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			TournamentQuestionProjection question = _activeTournament.Questions[_questionIndex];
			_progress.text = _localization.Get(
				"tournament.question.progress",
				(_questionIndex + 1).ToString("N0", culture),
				_activeTournament.QuestionCount.ToString("N0", culture));
			_question.text = _localization.Get(question.QuestionKey.Value);

			for (int index = 0; index < _answerButtons.Length; index++)
			{
				Button answerButton = _answerButtons[index];
				answerButton.text = _localization.Get(question.OptionKeys[index].Value);
				answerButton.SetEnabled(!_isSubmitting);
				answerButton.EnableInClassList(SelectedAnswerClass, index == _selectedOptionIndex);
			}

			bool isFinalQuestion = _answers.Count + 1 == _activeTournament.QuestionCount;
			_nextButton.text = _isSubmitting
				? _localization.Get("tournament.submitting")
				: _localization.Get(isFinalQuestion ? "tournament.submit" : "tournament.next");
			_nextButton.SetEnabled(!_isSubmitting && _selectedOptionIndex >= 0);
			_cancelButton.text = _localization.Get("tournament.cancel");
			_cancelButton.SetEnabled(!_isSubmitting);
		}

		private void RefreshResult()
		{
			_resultBackButton.SetEnabled(!_isSubmitting);

			if (_resultFeedbackKey != null)
			{
				_result.text = _localization.Get(_resultFeedbackKey);
				_rewardResult.text = _localization.Get("tournament.result.no-reward");

				return;
			}

			TournamentPlayResult result = _playResult.Value;
			CultureInfo culture = GetCulture(_localization.CurrentLocale);

			if (!result.Succeeded)
			{
				_result.text = _localization.Get(GetFailureKey(result.CommandResult.Status));
				_rewardResult.text = _localization.Get("tournament.result.no-reward");

				return;
			}

			if (result.IsReplay)
			{
				_result.text = _localization.Get("tournament.result.processed");
				_rewardResult.text = _localization.Get("tournament.result.no-reward");

				return;
			}

			string score = _localization.Get(
				"tournament.result.score",
				result.CorrectAnswers.ToString("N0", culture),
				result.QuestionCount.ToString("N0", culture));
			_result.text = _isPractice
				? _localization.Get("tournament.result.practice", score)
				: _localization.Get(result.Won ? "tournament.result.won" : "tournament.result.lost", score);

			if (!_isPractice && (result.CommandResult.MoneyDeltaMinor > 0 || result.CommandResult.XpDelta > 0))
			{
				_rewardResult.text = _localization.Get(
					"tournament.result.reward",
					FormatMoney(result.CommandResult.MoneyDeltaMinor, culture),
					result.CommandResult.XpDelta.ToString("N0", culture));
			}
			else
			{
				_rewardResult.text = _localization.Get("tournament.result.no-reward");
			}

			_resultBackButton.SetEnabled(!_isSubmitting);
		}

		private string FormatRemaining(long minutes, CultureInfo culture)
		{
			long days = minutes / GameCalendar.MinutesPerDay;
			long hours = minutes % GameCalendar.MinutesPerDay / GameCalendar.MinutesPerHour;
			long remainingMinutes = minutes % GameCalendar.MinutesPerHour;

			return _localization.Get(
				"tournament.time.remaining",
				days.ToString("N0", culture),
				hours.ToString("N0", culture),
				remainingMinutes.ToString("N0", culture));
		}

		private static string FormatMoney(long minorUnits, CultureInfo culture)
		{
			NumberFormatInfo numberFormat = (NumberFormatInfo)culture.NumberFormat.Clone();
			numberFormat.CurrencySymbol = "$";
			numberFormat.CurrencyDecimalDigits = 2;

			return ((decimal)minorUnits / 100m).ToString("C2", numberFormat);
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

		private static string GetFailureKey(CommandStatus status)
		{
			switch (status)
			{
				case CommandStatus.RequirementNotMet:
					return "tournament.lock.xp-required";
				case CommandStatus.TournamentCooldownActive:
					return "tournament.lock.cooldown-active";
				case CommandStatus.TournamentWinLimitExceeded:
					return "tournament.lock.win-limit";
				case CommandStatus.Busy:
					return "tournament.lock.busy";
				default:
					return "tournament.result.failed";
			}
		}

		private void CancelAttempt()
		{
			if (_isSubmitting)
			{
				return;
			}

			ResetAttempt();
			_resultFeedbackKey = null;
			RefreshContent();
		}

		private void ResetAttempt()
		{
			_activeTournament = null;
			_playResult = null;
			_answers.Clear();
			_questionIndex = 0;
			_selectedOptionIndex = -1;
			_isPractice = false;
		}
	}
}