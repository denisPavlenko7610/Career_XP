using System;
using System.Collections.Generic;

namespace CareerXP
{
	public static class RequirementEvaluator
	{
		public static RequirementResult Evaluate(RequirementNode node, RequirementContext context)
		{
			if (node == null)
			{
				throw new ArgumentNullException(nameof(node));
			}

			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			switch (node.Kind)
			{
				case RequirementKind.All:
					return EvaluateAll(node, context);
				case RequirementKind.Any:
					return EvaluateAny(node, context);
				case RequirementKind.Rank:
					return context.HasReachedRank(node.Reference) ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.RankTooLow, node.Reference);
				case RequirementKind.Course:
					return context.HasCourse(node.Reference) ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.CourseMissing, node.Reference);
				case RequirementKind.Software:
					return context.HasSoftware(node.Reference) ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.SoftwareMissing, node.Reference);
				case RequirementKind.MinKarma:
					return context.Character.Karma >= node.Amount ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.KarmaTooLow);
				case RequirementKind.MinPcRating:
					return context.PcRating >= node.Amount ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.PcRatingTooLow);
				case RequirementKind.TournamentWins:
					return context.TournamentWins >= node.Amount ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.TournamentWinsTooLow);
				case RequirementKind.MinXp:
					return context.Character.Xp >= node.Amount ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.XpTooLow);
			}

			throw new ArgumentOutOfRangeException(nameof(node), node.Kind, "unknown requirement kind");
		}

		public static RequirementResult CheckAction(ActionDefinition action, CharacterState state)
		{
			return CheckAction(action, state, StartingConfig.DefaultPcRating);
		}

		public static RequirementResult CheckAction(ActionDefinition action, CharacterState state, int pcRating)
		{
			if (action == null)
			{
				throw new ArgumentNullException(nameof(action));
			}

			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			if (action.Effects.TargetPcRating.HasValue && action.Effects.TargetPcRating.Value <= pcRating)
			{
				return RequirementResult.Fail(RequirementFailure.PcUpgradeAlreadyOwned, action.Id);
			}

			RequirementFailure failure = action.Requirements.Check(state);

			if (failure != RequirementFailure.None)
			{
				return RequirementResult.Fail(failure, action.Id);
			}

			if (!state.CanApplyEnergy(action.EnergyDelta))
			{
				return RequirementResult.Fail(RequirementFailure.EnergyTooLow, action.Id);
			}

			if (action.CostMinor > state.Wallet.Balance.Cents)
			{
				return RequirementResult.Fail(RequirementFailure.NotEnoughMoney, action.Id);
			}

			return RequirementResult.Met;
		}

		public static RequirementResult CheckPurchase(Money price, CharacterState state)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			return state.Wallet.CanSpend(price) ? RequirementResult.Met : RequirementResult.Fail(RequirementFailure.NotEnoughMoney);
		}

		public static RequirementNode ForGig(GigDefinition gig)
		{
			if (gig == null)
			{
				throw new ArgumentNullException(nameof(gig));
			}

			List<RequirementNode> parts = new List<RequirementNode>
			{
				RequirementNode.OfReference(gig.Id, RequirementKind.Rank, gig.RequiredRankId),
				RequirementNode.OfAmount(gig.Id, RequirementKind.MinPcRating, gig.MinPcRating)
			};

			if (gig.RequiredSoftwareId.HasValue)
			{
				parts.Add(RequirementNode.OfReference(gig.Id, RequirementKind.Software, gig.RequiredSoftwareId.Value));
			}

			return RequirementNode.All(gig.Id, parts);
		}

		public static RequirementNode ForPromotion(CareerRankDefinition rank)
		{
			if (rank == null)
			{
				throw new ArgumentNullException(nameof(rank));
			}

			List<RequirementNode> parts = new List<RequirementNode>
			{
				RequirementNode.OfAmount(rank.Id, RequirementKind.MinXp, rank.XpRequired),
				RequirementNode.OfAmount(rank.Id, RequirementKind.MinPcRating, rank.MinPcRating),
				RequirementNode.OfAmount(rank.Id, RequirementKind.MinKarma, rank.MinKarma),
				RequirementNode.OfAmount(rank.Id, RequirementKind.TournamentWins, rank.TournamentWinsRequired)
			};

			if (rank.RequiredCourseId.HasValue)
			{
				parts.Add(RequirementNode.OfReference(rank.Id, RequirementKind.Course, rank.RequiredCourseId.Value));
			}

			return RequirementNode.All(rank.Id, parts);
		}

		private static RequirementResult EvaluateAll(RequirementNode node, RequirementContext context)
		{
			foreach (RequirementNode child in node.Children)
			{
				RequirementResult result = Evaluate(child, context);

				if (!result.IsMet)
				{
					return result;
				}
			}

			return RequirementResult.Met;
		}

		private static RequirementResult EvaluateAny(RequirementNode node, RequirementContext context)
		{
			RequirementResult first = default;

			for (int i = 0; i < node.Children.Count; i++)
			{
				RequirementResult result = Evaluate(node.Children[i], context);

				if (result.IsMet)
				{
					return RequirementResult.Met;
				}

				if (i == 0)
				{
					first = result;
				}
			}

			return RequirementResult.Fail(RequirementFailure.NoAlternativeMet, first.Reference);
		}
	}
}
