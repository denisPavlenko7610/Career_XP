namespace CareerXP
{
	public sealed class WorldGigEraDefinition : IContentDefinition
	{
		public WorldGigEraDefinition(ContentId id, ContentId gigId, WorldTopic topic, int fromYear, string nameKey)
		{
			Id = DefinitionGuard.Id(id);
			GigId = DefinitionGuard.Id(gigId);
			Topic = topic;
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
		}

		public ContentId Id { get; }

		public ContentId GigId { get; }

		public WorldTopic Topic { get; }

		public int FromYear { get; }

		public string NameKey { get; }
	}
}
