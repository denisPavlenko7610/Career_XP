using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class FoodRestProjection
	{
		private readonly IReadOnlyList<FoodRestOptionProjection> _food;
		private readonly IReadOnlyList<FoodRestOptionProjection> _rest;

		internal FoodRestProjection(
			IEnumerable<FoodRestOptionProjection> food,
			IEnumerable<FoodRestOptionProjection> rest)
		{
			if (food == null)
			{
				throw new ArgumentNullException(nameof(food));
			}

			if (rest == null)
			{
				throw new ArgumentNullException(nameof(rest));
			}

			List<FoodRestOptionProjection> foodCopy = new List<FoodRestOptionProjection>(food);
			List<FoodRestOptionProjection> restCopy = new List<FoodRestOptionProjection>(rest);
			_food = foodCopy.AsReadOnly();
			_rest = restCopy.AsReadOnly();
		}

		public IReadOnlyList<FoodRestOptionProjection> Food
		{
			get { return _food; }
		}

		public IReadOnlyList<FoodRestOptionProjection> Rest
		{
			get { return _rest; }
		}
	}

	public sealed class FoodRestOptionProjection
	{
		internal FoodRestOptionProjection(
			ContentId id,
			string nameKey,
			long costMinor,
			int durationMinutes,
			GameSnapshot before,
			GameSnapshot after,
			bool isAvailable,
			RequirementFailure failure)
		{
			if (!id.IsValid)
			{
				throw new ArgumentException("A food or rest action requires a valid id", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(nameKey))
			{
				throw new ArgumentException("A food or rest action requires a name key", nameof(nameKey));
			}

			if (costMinor < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(costMinor), costMinor, "cost must not be negative");
			}

			if (durationMinutes <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(durationMinutes), durationMinutes, "duration must be positive");
			}

			Id = id;
			NameKey = nameKey;
			CostMinor = costMinor;
			DurationMinutes = durationMinutes;
			SatietyBefore = before.Satiety;
			SatietyAfter = after.Satiety;
			EnergyBefore = before.Energy;
			EnergyAfter = after.Energy;
			IsAvailable = isAvailable;
			Failure = failure;
		}

		public ContentId Id { get; }

		public string NameKey { get; }

		public long CostMinor { get; }

		public int DurationMinutes { get; }

		public int SatietyBefore { get; }

		public int SatietyAfter { get; }

		public int EnergyBefore { get; }

		public int EnergyAfter { get; }

		public bool IsAvailable { get; }

		public RequirementFailure Failure { get; }
	}
}