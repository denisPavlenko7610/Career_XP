namespace CareerXP
{
	public sealed class RequirementDefinition : IContentDefinition
	{
		public RequirementDefinition(ContentId id, RequirementNode root)
		{
			Id = DefinitionGuard.Id(id);

			if (root == null)
			{
				throw DefinitionGuard.Fail(id, "root", "must not be null");
			}

			Root = root;
		}

		public ContentId Id { get; }

		public RequirementNode Root { get; }
	}
}
