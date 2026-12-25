using System;
using RD.Timers;

namespace CareerXP.Presentation
{
	public sealed class ActivityRunner
	{
		private const double BaseSeconds = 1.5d;
		private const double SecondsPerSquareRootHour = 1.5d;

		private readonly CountdownTimer _timer = new CountdownTimer(BaseSeconds);
		private Action _completed;
		private Action _cancelled;
		private double _speed = 1d;

		public event Action StateChanged;

		public bool IsRunning { get; private set; }

		public string NameKey { get; private set; }

		public int GameMinutes { get; private set; }

		public double Progress
		{
			get { return IsRunning ? _timer.Progress : 0d; }
		}

		public double Speed
		{
			get { return _speed; }
			set
			{
				if (value <= 0d || double.IsNaN(value) || double.IsInfinity(value))
				{
					throw new ArgumentOutOfRangeException(nameof(value), value, "Speed must be finite and greater than zero");
				}

				_speed = value;
			}
		}

		public static double GetSeconds(int gameMinutes)
		{
			if (gameMinutes <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(gameMinutes), gameMinutes, "An activity must take game time");
			}

			return BaseSeconds + SecondsPerSquareRootHour * Math.Sqrt((double)gameMinutes / GameCalendar.MinutesPerHour);
		}

		public bool TryStart(string nameKey, int gameMinutes, Action completed, Action cancelled)
		{
			if (string.IsNullOrWhiteSpace(nameKey))
			{
				throw new ArgumentException("An activity name key is required", nameof(nameKey));
			}

			if (completed == null)
			{
				throw new ArgumentNullException(nameof(completed));
			}

			if (cancelled == null)
			{
				throw new ArgumentNullException(nameof(cancelled));
			}

			double seconds = GetSeconds(gameMinutes);

			if (IsRunning)
			{
				return false;
			}

			_timer.Restart(seconds);
			_completed = completed;
			_cancelled = cancelled;
			NameKey = nameKey;
			GameMinutes = gameMinutes;
			IsRunning = true;
			StateChanged?.Invoke();

			return true;
		}

		public void Tick(double elapsedSeconds, bool canComplete)
		{
			if (!IsRunning)
			{
				return;
			}

			_timer.Tick(elapsedSeconds * _speed);

			if (canComplete && _timer.State == CountdownTimerState.Completed)
			{
				Finish(_completed);
			}
		}

		public void Cancel()
		{
			if (IsRunning)
			{
				Finish(_cancelled);
			}
		}

		private void Finish(Action callback)
		{
			_completed = null;
			_cancelled = null;
			IsRunning = false;
			_timer.Reset();
			StateChanged?.Invoke();
			callback();
		}
	}
}
