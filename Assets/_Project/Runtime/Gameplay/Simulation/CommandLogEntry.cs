namespace CareerXP
{
	public readonly struct CommandLogEntry
	{
		public CommandLogEntry(long sequence, long minute, string command, CommandOutcome outcome, string detail)
		{
			Sequence = sequence;
			Minute = minute;
			Command = command;
			Outcome = outcome;
			Detail = detail;
		}

		public long Sequence { get; }

		public long Minute { get; }

		public string Command { get; }

		public CommandOutcome Outcome { get; }

		public string Detail { get; }
	}
}
