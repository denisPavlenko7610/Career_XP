using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using RD.Localization;
using RD.Notifications;

namespace CareerXP.Presentation
{
	public sealed class ActionCommandFeedbackService
	{
		private readonly GameSession _session;
		private readonly IGameSessionCommandHandlerProvider<ActionCommandHandler> _handlerProvider;
		private readonly AutoSaveCommandService _autoSave;
		private readonly NotificationCenter _notifications;
		private readonly ILocalizationService _localization;

		public ActionCommandFeedbackService(
			GameSession session,
			IGameSessionCommandHandlerProvider<ActionCommandHandler> handlerProvider,
			AutoSaveCommandService autoSave,
			NotificationCenter notifications,
			ILocalizationService localization
		)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_handlerProvider = handlerProvider ?? throw new ArgumentNullException(nameof(handlerProvider));
			_autoSave = autoSave ?? throw new ArgumentNullException(nameof(autoSave));
			_notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
		}

		public event Action<PerformActionCommand> CommandHandled;

		public async Task ExecuteAsync(PerformActionCommand command, CancellationToken cancellationToken = default)
		{
			try
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (!_handlerProvider.TryGetHandler(out ActionCommandHandler handler))
				{
					PostError(_localization.Get("action.result.failed"), NotificationKind.Error);

					return;
				}

				AutoSaveCommandTicket ticket = _autoSave.Begin(_session, handler, command, cancellationToken);

				if (!ticket.CommandResult.Succeeded)
				{
					ShowCommandFailure(ticket.CommandResult);

					return;
				}

				ShowSuccess(ticket.CommandResult);
				await CompleteSaveAsync(ticket, cancellationToken);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception)
			{
				PostError(_localization.Get("action.result.failed"), NotificationKind.Error);
			}
			finally
			{
				CommandHandled?.Invoke(command);
			}
		}

		public async Task ExecuteGigAsync(
			GigWorkCommandHandler handler,
			PerformGigCommand command,
			CancellationToken cancellationToken = default)
		{
			if (handler == null)
			{
				throw new ArgumentNullException(nameof(handler));
			}

			try
			{
				AutoSaveCommandTicket ticket = _autoSave.Begin(_session, handler, command, cancellationToken);

				if (!ticket.CommandResult.Succeeded)
				{
					ShowCommandFailure(ticket.CommandResult);

					return;
				}

				ShowSuccess(ticket.CommandResult);
				await CompleteSaveAsync(ticket, cancellationToken);
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception)
			{
				PostError(_localization.Get("action.result.failed"), NotificationKind.Error);
			}
		}

		public void ShowResult(AutoSaveCommandResult result)
		{
			if (!result.CommandResult.Succeeded)
			{
				ShowCommandFailure(result.CommandResult);

				return;
			}

			ShowSuccess(result.CommandResult);

			if (result.SaveStatus.HasValue && result.SaveStatus.Value != CareerXP.SaveStatus.Succeeded)
			{
				ShowSaveWarning(result.SaveStatus.Value);
			}
		}

		public void ShowUnpaidRentWarning(CommandResult result)
		{
			if (!result.Succeeded || result.IsReplay || !result.UnpaidRent.HasValue)
			{
				return;
			}

			ShowUnpaidRentWarning(result.UnpaidRent.Value);
		}

		private async Task CompleteSaveAsync(AutoSaveCommandTicket ticket, CancellationToken cancellationToken)
		{
			try
			{
				SaveStatus? status = await ticket.SaveTask;

				if (!cancellationToken.IsCancellationRequested && status.HasValue && status.Value != CareerXP.SaveStatus.Succeeded)
				{
					ShowSaveWarning(status.Value);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception)
			{
				if (!cancellationToken.IsCancellationRequested)
				{
					PostError(_localization.Get("save.error.failed"), NotificationKind.Warning);
				}
			}
		}

		private void ShowSuccess(CommandResult result)
		{
			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			string moneyDelta = FormatMoneyDelta(result.MoneyDeltaMinor, culture);
			string xpDelta = FormatSigned(result.XpDelta, culture);
			string message = _localization.Get("action.result.success", moneyDelta, xpDelta);
			_notifications.Post(new NotificationRequest(message, NotificationKind.Success, key: "action-result"));

			ShowUnpaidRentWarning(result);
		}

		private void ShowUnpaidRentWarning(UnpaidRentEvent unpaidRent)
		{
			CultureInfo culture = GetCulture(_localization.CurrentLocale);
			string rent = RoomText.FormatMoney(unpaidRent.RentMinor, culture);
			string shortfall = RoomText.FormatMoney(unpaidRent.ShortfallMinor, culture);
			string warning = _localization.Get("housing.rent.unpaid", rent, shortfall);
			_notifications.Post(new NotificationRequest(
				warning,
				NotificationKind.Warning,
				key: "housing-rent-unpaid",
				priority: 20));
		}

		private void ShowCommandFailure(CommandResult result)
		{
			if (result.Status == CommandStatus.Busy)
			{
				PostError(_localization.Get("action.result.busy"), NotificationKind.Warning);

				return;
			}

			string message = result.Failure == RequirementFailure.None
				? _localization.Get("action.result.failed")
				: _localization.Get(ActionCardView.GetFailureKey(result.Failure));
			PostError(message, NotificationKind.Error);
		}

		private void ShowSaveWarning(SaveStatus status)
		{
			string key = status == SaveStatus.QuotaExceeded ? "save.error.quota" : "save.error.failed";
			PostError(_localization.Get(key), NotificationKind.Warning);
		}

		private void PostError(string message, NotificationKind kind)
		{
			_notifications.Post(new NotificationRequest(message, kind, priority: 10));
		}

		private static string FormatMoneyDelta(long minorUnits, CultureInfo culture)
		{
			string sign = minorUnits > 0 ? "+" : minorUnits < 0 ? "−" : string.Empty;

			return sign + RoomText.FormatMoney(Math.Abs(minorUnits), culture);
		}

		private static string FormatSigned(long value, CultureInfo culture)
		{
			if (value > 0)
			{
				return "+" + value.ToString("N0", culture);
			}

			if (value < 0)
			{
				return "−" + Math.Abs((decimal)value).ToString("N0", culture);
			}

			return "0";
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
	}
}