namespace CareerXP.Presentation
{
	public enum RoomGoalStepKind
	{
		Xp,
		Course,
		PcRating,
		Tournament,
		Karma
	}

	public sealed class RoomGoalStep
	{
		public RoomGoalStep(RoomGoalStepKind kind, long current, long required, bool isDone)
		{
			Kind = kind;
			Current = current;
			Required = required;
			IsDone = isDone;
		}

		public RoomGoalStepKind Kind { get; }

		public long Current { get; }

		public long Required { get; }

		public bool IsDone { get; }

		public float Progress
		{
			get
			{
				if (IsDone)
				{
					return 1f;
				}

				if (Required <= 0 || Current <= 0)
				{
					return 0f;
				}

				return Current >= Required ? 1f : (float)Current / Required;
			}
		}
	}
}
