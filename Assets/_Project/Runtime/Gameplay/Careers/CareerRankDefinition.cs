namespace CareerXP
{
	public sealed class CareerRankDefinition : IContentDefinition
	{
		public CareerRankDefinition(ContentId id, string nameKey, int rank, int xpRequired, long payMinorPerHour, int minPcRating, ContentId? requiredCourseId, int minKarma, int tournamentWinsRequired)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
			Rank = DefinitionGuard.Positive(id, "rank", rank);
			XpRequired = DefinitionGuard.NotNegative(id, "xpRequired", xpRequired);
			PayMinorPerHour = DefinitionGuard.NotNegative(id, "payMinorPerHour", payMinorPerHour);
			MinPcRating = DefinitionGuard.NotNegative(id, "minPcRating", minPcRating);
			RequiredCourseId = requiredCourseId;
			MinKarma = minKarma;
			TournamentWinsRequired = DefinitionGuard.NotNegative(id, "tournamentWinsRequired", tournamentWinsRequired);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public int Rank { get; }

		public int XpRequired { get; }

		public long PayMinorPerHour { get; }

		public int MinPcRating { get; }

		public ContentId? RequiredCourseId { get; }

		public int MinKarma { get; }

		public int TournamentWinsRequired { get; }
	}
}
