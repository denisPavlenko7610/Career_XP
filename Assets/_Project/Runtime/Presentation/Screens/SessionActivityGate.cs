using System;
using RD.Localization;
using RD.Notifications;

namespace CareerXP.Presentation
{
	public sealed class SessionActivityGate
	{
		private readonly GameSession _session;
		private readonly ActivityRunner _activities;
		private readonly NotificationCenter _notifications;
		private readonly ILocalizationService _localization;
		private Guid _sessionId;

		public SessionActivityGate(
			GameSession session,
			ActivityRunner activities,
			NotificationCenter notifications,
			ILocalizationService localization
		)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_activities = activities ?? throw new ArgumentNullException(nameof(activities));
			_notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
			_localization = localization ?? throw new ArgumentNullException(nameof(localization));
		}

		public bool IsBlocked()
		{
			if (!_activities.IsRunning)
			{
				return false;
			}

			_notifications.Post(new NotificationRequest(
				_localization.Get("action.result.busy"),
				NotificationKind.Warning,
				key: "activity-busy"));

			return true;
		}

		public void Start(string nameKey, int gameMinutes, Action completed, Action cancelled)
		{
			_sessionId = _session.SessionId;
			_activities.TryStart(nameKey, gameMinutes, completed, cancelled);
		}

		public void CancelIfSessionChanged()
		{
			if (_activities.IsRunning && (!_session.HasState || _session.SessionId != _sessionId))
			{
				_activities.Cancel();
			}
		}
	}
}
