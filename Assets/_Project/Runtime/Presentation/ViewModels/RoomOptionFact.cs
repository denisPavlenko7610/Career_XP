using System;

namespace CareerXP.Presentation
{
	public sealed class RoomOptionFact
	{
		public RoomOptionFact(string icon, string text, bool isGain)
		{
			Icon = icon;
			Text = text ?? throw new ArgumentNullException(nameof(text));
			IsGain = isGain;
		}

		public string Icon { get; }

		public string Text { get; }

		public bool IsGain { get; }
	}
}
