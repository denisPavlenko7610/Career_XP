using System;

namespace CareerXP
{
	public sealed class SoftwareDefinition : IContentDefinition
	{
		public SoftwareDefinition(ContentId id, string nameKey, SoftwareCategory category, long priceMinor)
		{
			Id = DefinitionGuard.Id(id);
			NameKey = DefinitionGuard.Text(id, "nameKey", nameKey);

			if (!Enum.IsDefined(typeof(SoftwareCategory), category))
			{
				throw DefinitionGuard.Fail(id, "category", "is not supported");
			}

			Category = category;
			PriceMinor = DefinitionGuard.NotNegative(id, "priceMinor", priceMinor);
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public SoftwareCategory Category { get; }

		public long PriceMinor { get; }
	}
}