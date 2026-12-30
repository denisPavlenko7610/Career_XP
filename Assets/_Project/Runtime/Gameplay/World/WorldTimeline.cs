using System;
using System.Collections.Generic;

namespace CareerXP
{
	public sealed class WorldTimeline
	{
		public const int MinimumDemandBps = 7000;
		public const int MaximumDemandBps = 14000;
		public const int VacancySlotDays = 2;
		public const int VacanciesPerSlot = 3;
		public const int ChoiceSlotDays = 3;
		public const int MaximumDay = 4000;

		private const int IncidentChanceBps = 6000;
		private const int BusyDayMilestones = 2;
		private const int ChoiceMemorySlots = 5;
		private const ulong IncidentStream = 1UL;
		private const ulong VacancyStream = 2UL;
		private const ulong ChoiceStream = 3UL;

		private readonly WorldCatalog _catalog;
		private readonly long _seed;
		private readonly List<WorldNews> _news = new List<WorldNews>();
		private readonly List<WorldChoiceDefinition> _choices = new List<WorldChoiceDefinition>();
		private readonly Dictionary<ContentId, int> _lastIncidentDays = new Dictionary<ContentId, int>();
		private int _generatedDays;

		public WorldTimeline(WorldCatalog catalog, long seed)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_seed = seed;
		}

		public WorldCatalog Catalog
		{
			get { return _catalog; }
		}

		public static int GetDay(long minute)
		{
			if (minute < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(minute), minute, "minute must not be negative");
			}

			return (int)Math.Min(MaximumDay, minute / GameCalendar.MinutesPerDay);
		}

		public int GetYear(long minute)
		{
			return GetYearOfDay(GetDay(minute));
		}

		public IReadOnlyList<WorldNews> GetNews(long minute)
		{
			int day = GetDay(minute);
			GenerateNews(day);
			int count = _news.Count;

			while (count > 0 && _news[count - 1].Day > day)
			{
				count--;
			}

			return _news.GetRange(0, count).AsReadOnly();
		}

		public int GetDemandBps(WorldTopic topic, long minute)
		{
			int day = GetDay(minute);
			int demand = RewardCalculator.NeutralMultiplierBps;

			foreach (WorldNews news in GetNews(minute))
			{
				if (news.Definition.Topic == topic && news.IsActive(day))
				{
					demand += news.Definition.DemandBps - RewardCalculator.NeutralMultiplierBps;
				}
			}

			return Math.Max(MinimumDemandBps, Math.Min(MaximumDemandBps, demand));
		}

		public IReadOnlyList<WorldVacancyDefinition> GetVacancies(long minute)
		{
			int slot = GetDay(minute) / VacancySlotDays;
			int year = GetYearOfDay(slot * VacancySlotDays);
			List<WorldVacancyDefinition> pool = new List<WorldVacancyDefinition>();

			foreach (WorldVacancyDefinition vacancy in _catalog.Vacancies.All)
			{
				if (year >= vacancy.FromYear && year <= vacancy.ToYear)
				{
					pool.Add(vacancy);
				}
			}

			GameRandom random = CreateRandom(VacancyStream, slot);

			for (int index = 0; index < Math.Min(VacanciesPerSlot, pool.Count); index++)
			{
				int picked = random.Range(index, pool.Count);
				(pool[index], pool[picked]) = (pool[picked], pool[index]);
			}

			if (pool.Count > VacanciesPerSlot)
			{
				pool.RemoveRange(VacanciesPerSlot, pool.Count - VacanciesPerSlot);
			}

			return pool.AsReadOnly();
		}

		public int GetVacancyDaysLeft(long minute)
		{
			return VacancySlotDays - GetDay(minute) % VacancySlotDays;
		}

		public int GetChoiceDaysLeft(long minute)
		{
			return ChoiceSlotDays - GetDay(minute) % ChoiceSlotDays;
		}

		public bool TryGetChoice(long minute, out WorldChoiceDefinition choice, out Guid operationId)
		{
			int slot = GetDay(minute) / ChoiceSlotDays;

			while (_choices.Count <= slot)
			{
				_choices.Add(PickChoice(_choices.Count));
			}

			choice = _choices[slot];
			operationId = GetChoiceOperationId(slot);

			return choice != null;
		}

		public static bool IsChoiceOperationId(Guid operationId)
		{
			int slot = BitConverter.ToInt32(operationId.ToByteArray(), 0);

			return slot > 0 && GetChoiceOperationId(slot) == operationId;
		}

		private static Guid GetChoiceOperationId(int slot)
		{
			return new Guid(slot, 0x4358, 0x4C57, 0xC4, 0x01, 0, 0, 0, 0, 0, 1);
		}

		private int GetYearOfDay(int day)
		{
			return _catalog.StartYear + day / _catalog.DaysPerYear;
		}

		private void GenerateNews(int lastDay)
		{
			for (int day = _generatedDays; day <= lastDay; day++)
			{
				int milestones = AddMilestones(day);

				if (milestones < BusyDayMilestones)
				{
					AddIncident(day);
				}

				_generatedDays = day + 1;
			}
		}

		private int AddMilestones(int day)
		{
			int year = GetYearOfDay(day);
			int daysPerHalf = _catalog.DaysPerYear / 2;
			int count = 0;

			foreach (WorldEventDefinition milestone in _catalog.Milestones.All)
			{
				int milestoneDay = (milestone.FromYear - _catalog.StartYear) * _catalog.DaysPerYear + (milestone.Half - 1) * daysPerHalf;

				if (milestoneDay == day)
				{
					_news.Add(new WorldNews(milestone, day, year));
					count++;
				}
			}

			return count;
		}

		private void AddIncident(int day)
		{
			GameRandom random = CreateRandom(IncidentStream, day);

			if (!random.Chance(IncidentChanceBps))
			{
				return;
			}

			int year = GetYearOfDay(day);
			List<WorldEventDefinition> pool = new List<WorldEventDefinition>();

			foreach (WorldEventDefinition incident in _catalog.Incidents.All)
			{
				bool isCoolingDown = _lastIncidentDays.TryGetValue(incident.Id, out int lastDay)
					&& day - lastDay < incident.CooldownDays;

				if (!isCoolingDown && year >= incident.FromYear && year <= incident.ToYear)
				{
					pool.Add(incident);
				}
			}

			if (pool.Count == 0)
			{
				return;
			}

			WorldEventDefinition picked = pool[random.Next(pool.Count)];
			_lastIncidentDays[picked.Id] = day;
			_news.Add(new WorldNews(picked, day, year));
		}

		private WorldChoiceDefinition PickChoice(int slot)
		{
			if (slot == 0)
			{
				return null;
			}

			int year = GetYearOfDay(slot * ChoiceSlotDays);
			List<WorldChoiceDefinition> pool = new List<WorldChoiceDefinition>();

			foreach (WorldChoiceDefinition choice in _catalog.Choices.All)
			{
				if (year >= choice.FromYear && year <= choice.ToYear && !WasRecentlyPicked(choice, slot))
				{
					pool.Add(choice);
				}
			}

			return pool.Count == 0 ? null : pool[CreateRandom(ChoiceStream, slot).Next(pool.Count)];
		}

		private bool WasRecentlyPicked(WorldChoiceDefinition choice, int slot)
		{
			for (int index = Math.Max(0, slot - ChoiceMemorySlots); index < slot; index++)
			{
				if (ReferenceEquals(_choices[index], choice))
				{
					return true;
				}
			}

			return false;
		}

		private GameRandom CreateRandom(ulong stream, int index)
		{
			ulong mixed = GameRandom.FromSeed(_seed).NextUInt64() ^ (stream << 32) ^ (uint)index;

			return GameRandom.FromState(GameRandom.FromState(mixed).NextUInt64());
		}
	}
}
