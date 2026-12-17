using System.Threading;
using System.Threading.Tasks;

namespace CareerXP
{
	public interface ISavePort<TData> where TData : class
	{
		Task<SaveResult<TData>> LoadAsync(CancellationToken cancellationToken = default);

		Task<SaveResult<TData>> LoadBackupAsync(CancellationToken cancellationToken = default);

		Task<SaveResult<TData>> SaveAsync(TData data, CancellationToken cancellationToken = default);

		Task<SaveResult<TData>> DeleteAsync(CancellationToken cancellationToken = default);
	}
}