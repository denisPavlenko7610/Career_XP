using System.Threading;
using System.Threading.Tasks;

namespace CareerXP
{
	public interface IGameSessionSavePort
	{
		Task<SaveResult<GameSessionSaveData>> LoadAsync(CancellationToken cancellationToken = default);

		Task<SaveResult<GameSessionSaveData>> LoadBackupAsync(CancellationToken cancellationToken = default);

		Task<SaveResult<GameSessionSaveData>> SaveAsync(GameSessionSaveData data, CancellationToken cancellationToken = default);

		Task<SaveResult<GameSessionSaveData>> DeleteAsync(CancellationToken cancellationToken = default);
	}
}