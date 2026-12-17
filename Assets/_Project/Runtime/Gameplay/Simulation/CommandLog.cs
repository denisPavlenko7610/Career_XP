using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class CommandLog
	{
		public const int DefaultCapacity = 1000;

		private readonly Queue<CommandLogEntry> _entries = new Queue<CommandLogEntry>();
		private readonly int _capacity;

		public CommandLog(int capacity = DefaultCapacity)
		{
			if (capacity < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 1");
			}

			_capacity = capacity;
		}

		public int Count
		{
			get { return _entries.Count; }
		}

		public long TotalRecorded { get; private set; }

		public CommandLogEntry Record(long minute, string command, CommandOutcome outcome, string detail = "")
		{
			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			if (string.IsNullOrWhiteSpace(command))
			{
				throw new ArgumentException("command must not be empty", nameof(command));
			}

			TotalRecorded++;

			CommandLogEntry entry = new CommandLogEntry(TotalRecorded, minute, command, outcome, detail ?? string.Empty);

			_entries.Enqueue(entry);

			while (_entries.Count > _capacity)
			{
				_entries.Dequeue();
			}

			return entry;
		}

		public IReadOnlyList<CommandLogEntry> Snapshot()
		{
			return Array.AsReadOnly(_entries.ToArray());
		}
	}
}
