using System.Threading.Tasks;

namespace CareerXP
{
	public readonly struct AutoSaveCommandTicket
	{
		internal AutoSaveCommandTicket(CommandResult commandResult, Task<SaveStatus?> saveTask)
		{
			CommandResult = commandResult;
			SaveTask = saveTask;
		}

		public CommandResult CommandResult { get; }

		public Task<SaveStatus?> SaveTask { get; }
	}
}