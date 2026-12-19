using System.Threading.Tasks;

namespace CareerXP
{
	public readonly struct AutoSaveTournamentCommandTicket
	{
		internal AutoSaveTournamentCommandTicket(TournamentPlayResult playResult, Task<SaveStatus?> saveTask)
		{
			PlayResult = playResult;
			SaveTask = saveTask;
		}

		public TournamentPlayResult PlayResult { get; }

		public Task<SaveStatus?> SaveTask { get; }
	}
}