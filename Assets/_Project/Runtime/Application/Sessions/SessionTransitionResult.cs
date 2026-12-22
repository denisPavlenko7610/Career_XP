using System;

namespace CareerXP
{
	public enum SessionTransitionStatus
	{
		Succeeded,
		Cancelled,
		Busy,
		NotFound,
		InvalidData,
		QuotaExceeded,
		Unavailable,
		Failed,
		RecoveryUnavailable
	}

	public readonly struct SessionTransitionResult
	{
		private SessionTransitionResult(SessionTransitionStatus status, GameSession session)
		{
			Status = status;
			Session = session;
		}

		public SessionTransitionStatus Status { get; }

		public GameSession Session { get; }

		public bool Succeeded
		{
			get { return Status == SessionTransitionStatus.Succeeded; }
		}

		public static SessionTransitionResult Success(GameSession session)
		{
			if (session == null)
			{
				throw new ArgumentNullException(nameof(session));
			}

			return new SessionTransitionResult(SessionTransitionStatus.Succeeded, session);
		}

		public static SessionTransitionResult SuccessWithoutSession()
		{
			return new SessionTransitionResult(SessionTransitionStatus.Succeeded, null);
		}

		public static SessionTransitionResult Failure(SessionTransitionStatus status)
		{
			if (status == SessionTransitionStatus.Succeeded)
			{
				throw new ArgumentOutOfRangeException(nameof(status));
			}

			return new SessionTransitionResult(status, null);
		}
	}
}