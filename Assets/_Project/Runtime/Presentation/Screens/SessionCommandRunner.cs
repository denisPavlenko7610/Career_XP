using System;
using System.Threading.Tasks;
using UnityEngine;

namespace CareerXP.Presentation
{
	public sealed class SessionCommandRunner
	{
		private readonly ActionCommandFeedbackService _feedback;

		public SessionCommandRunner(ActionCommandFeedbackService feedback)
		{
			_feedback = feedback ?? throw new ArgumentNullException(nameof(feedback));
		}

		public async Task RunAsync(Func<Task> command, Action failed, Action released)
		{
			if (command == null)
			{
				throw new ArgumentNullException(nameof(command));
			}

			if (released == null)
			{
				throw new ArgumentNullException(nameof(released));
			}

			try
			{
				await command();
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				failed?.Invoke();
			}
			finally
			{
				released();
			}
		}

		public void ShowRoomResult(SessionShellView view, AutoSaveCommandResult result)
		{
			if (view != null && view.IsRoomVisible)
			{
				_feedback.ShowResult(result);
			}
		}
	}
}
