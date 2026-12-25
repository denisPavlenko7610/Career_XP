using System;

namespace CareerXP.Presentation
{
	public enum RoomFinish
	{
		Plain,
		Warm,
		Light
	}

	public readonly struct RoomLook : IEquatable<RoomLook>
	{
		public RoomLook(int deskLevel, int diplomas, bool hasTrophy, bool hasPoster, bool hasNeonSign, RoomFinish finish)
		{
			DeskLevel = deskLevel;
			Diplomas = diplomas;
			HasTrophy = hasTrophy;
			HasPoster = hasPoster;
			HasNeonSign = hasNeonSign;
			Finish = finish;
		}

		public int DeskLevel { get; }

		public int Diplomas { get; }

		public bool HasTrophy { get; }

		public bool HasPoster { get; }

		public bool HasNeonSign { get; }

		public RoomFinish Finish { get; }

		public bool Equals(RoomLook other)
		{
			return DeskLevel == other.DeskLevel
				&& Diplomas == other.Diplomas
				&& HasTrophy == other.HasTrophy
				&& HasPoster == other.HasPoster
				&& HasNeonSign == other.HasNeonSign
				&& Finish == other.Finish;
		}

		public override bool Equals(object obj)
		{
			return obj is RoomLook other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(DeskLevel, Diplomas, HasTrophy, HasPoster, HasNeonSign, Finish);
		}
	}
}
