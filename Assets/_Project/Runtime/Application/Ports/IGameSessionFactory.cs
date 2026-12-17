using System.Threading;
using System.Threading.Tasks;

namespace CareerXP
{
	public interface IGameSessionFactory
	{
		Task<GameSessionState> CreateNewAsync(long seed, CancellationToken cancellationToken = default);

		Task<GameSessionState> RestoreAsync(GameSessionSaveData data, CancellationToken cancellationToken = default);
	}
}