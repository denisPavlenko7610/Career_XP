using System;

namespace CareerXP.Presentation
{
	public sealed class RoomSummary
	{
		public RoomSummary(string text, string value, float progress = -1f)
		{
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Value = value ?? throw new ArgumentNullException(nameof(value));
			Progress = progress;
		}

		public string Text { get; }

		public string Value { get; }

		public float Progress { get; }
	}
}
