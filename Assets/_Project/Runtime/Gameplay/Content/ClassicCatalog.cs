using System;

namespace CareerXP
{
	public sealed class ClassicCatalog
	{
		public ClassicCatalog(
			ContentCatalog<ActionDefinition> actions,
			ContentCatalog<FoodDefinition> food,
			ContentCatalog<RestDefinition> rest,
			ContentCatalog<CareerRankDefinition> ranks,
			ContentCatalog<GigDefinition> gigs)
		{
			Actions = actions ?? throw new ArgumentNullException(nameof(actions));
			Food = food ?? throw new ArgumentNullException(nameof(food));
			Rest = rest ?? throw new ArgumentNullException(nameof(rest));
			Ranks = ranks ?? throw new ArgumentNullException(nameof(ranks));
			Gigs = gigs ?? throw new ArgumentNullException(nameof(gigs));

			foreach (GigDefinition gig in gigs.All)
			{
				if (!ranks.Contains(gig.RequiredRankId))
				{
					throw DefinitionGuard.Fail(gig.Id, "requiredRankId", "refers to unknown rank " + gig.RequiredRankId.Value);
				}
			}
		}

		public ContentCatalog<ActionDefinition> Actions { get; }

		public ContentCatalog<FoodDefinition> Food { get; }

		public ContentCatalog<RestDefinition> Rest { get; }

		public ContentCatalog<CareerRankDefinition> Ranks { get; }

		public ContentCatalog<GigDefinition> Gigs { get; }
	}
}
