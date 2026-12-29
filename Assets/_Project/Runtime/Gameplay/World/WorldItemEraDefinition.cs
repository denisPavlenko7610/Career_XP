namespace CareerXP
{
	public sealed class WorldItemEraDefinition : IContentDefinition
	{
		public WorldItemEraDefinition(ContentId id, ContentId itemId, int fromYear, string nameKey)
		{
			Id = DefinitionGuard.Id(id);
			ItemId = DefinitionGuard.Id(itemId);
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);
		}

		public ContentId Id { get; }

		public ContentId ItemId { get; }

		public int FromYear { get; }

		public string NameKey { get; }
	}
}
