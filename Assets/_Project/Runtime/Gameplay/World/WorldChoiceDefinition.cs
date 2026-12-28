using System;

namespace CareerXP
{
	public sealed class WorldChoiceDefinition : IContentDefinition
	{
		public const int OptionCount = 2;

		private readonly WorldChoiceOption[] _options;

		public WorldChoiceDefinition(ContentId id, int fromYear, int toYear, WorldChoiceOption first, WorldChoiceOption second)
		{
			Id = DefinitionGuard.Id(id);
			FromYear = DefinitionGuard.Positive(id, "fromYear", fromYear);
			ToYear = toYear;
			_options = new[] { first, second };

			if (toYear < fromYear)
			{
				throw DefinitionGuard.Fail(id, "toYear", "must not be before fromYear");
			}

			bool hasFreeOption = false;

			foreach (WorldChoiceOption option in _options)
			{
				DefinitionGuard.NotNegative(id, "xpHours", option.XpHours);
				hasFreeOption |= option.MoneyHours >= 0 && option.Energy >= 0;
			}

			if (!hasFreeOption)
			{
				throw DefinitionGuard.Fail(id, "options", "must include one that costs neither money nor energy");
			}
		}

		public ContentId Id { get; }

		public int FromYear { get; }

		public int ToYear { get; }

		public string TitleKey
		{
			get { return Id.Value + ".title"; }
		}

		public string BodyKey
		{
			get { return Id.Value + ".body"; }
		}

		public WorldChoiceOption GetOption(int index)
		{
			if (index < 0 || index >= OptionCount)
			{
				throw new ArgumentOutOfRangeException(nameof(index), index, "index must point to one of the options");
			}

			return _options[index];
		}

		public string GetOptionKey(int index)
		{
			return Id.Value + (index == 0 ? ".a" : ".b");
		}
	}
}
