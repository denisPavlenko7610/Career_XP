using System.Collections.Generic;

namespace CareerXP
{
	public sealed class RequirementNode
	{
		public const int MaximumDepth = 8;

		private RequirementNode(RequirementKind kind, IReadOnlyList<RequirementNode> children, ContentId reference, int amount)
		{
			Kind = kind;
			Children = children;
			Reference = reference;
			Amount = amount;
		}

		public RequirementKind Kind { get; }

		public IReadOnlyList<RequirementNode> Children { get; }

		public ContentId Reference { get; }

		public int Amount { get; }

		public int Depth
		{
			get
			{
				int deepest = 0;

				foreach (RequirementNode child in Children)
				{
					if (child.Depth > deepest)
					{
						deepest = child.Depth;
					}
				}

				return deepest + 1;
			}
		}

		public static RequirementNode All(ContentId owner, IReadOnlyList<RequirementNode> children)
		{
			return Group(owner, RequirementKind.All, children);
		}

		public static RequirementNode Any(ContentId owner, IReadOnlyList<RequirementNode> children)
		{
			return Group(owner, RequirementKind.Any, children);
		}

		public static RequirementNode OfReference(ContentId owner, RequirementKind kind, ContentId reference)
		{
			if (kind != RequirementKind.Rank && kind != RequirementKind.Course && kind != RequirementKind.Software)
			{
				throw DefinitionGuard.Fail(owner, "requirement", kind + " is not a reference requirement");
			}

			if (!reference.IsValid)
			{
				throw DefinitionGuard.Fail(owner, kind.ToString(), "is missing or invalid");
			}

			return new RequirementNode(kind, System.Array.AsReadOnly(new RequirementNode[0]), reference, 0);
		}

		public static RequirementNode OfAmount(ContentId owner, RequirementKind kind, int amount)
		{
			if (kind != RequirementKind.MinKarma && kind != RequirementKind.MinPcRating && kind != RequirementKind.TournamentWins && kind != RequirementKind.MinXp)
			{
				throw DefinitionGuard.Fail(owner, "requirement", kind + " is not a numeric requirement");
			}

			if (kind != RequirementKind.MinKarma)
			{
				DefinitionGuard.NotNegative(owner, kind.ToString(), amount);
			}

			return new RequirementNode(kind, System.Array.AsReadOnly(new RequirementNode[0]), default, amount);
		}

		private static RequirementNode Group(ContentId owner, RequirementKind kind, IReadOnlyList<RequirementNode> children)
		{
			if (children == null || children.Count == 0)
			{
				throw DefinitionGuard.Fail(owner, kind.ToString(), "must contain at least one requirement");
			}

			List<RequirementNode> items = new List<RequirementNode>(children.Count);

			foreach (RequirementNode child in children)
			{
				if (child == null)
				{
					throw DefinitionGuard.Fail(owner, kind.ToString(), "contains a null requirement");
				}

				items.Add(child);
			}

			RequirementNode node = new RequirementNode(kind, items.AsReadOnly(), default, 0);

			if (node.Depth > MaximumDepth)
			{
				throw DefinitionGuard.Fail(owner, kind.ToString(), "is nested deeper than " + MaximumDepth + " levels");
			}

			return node;
		}
	}
}
