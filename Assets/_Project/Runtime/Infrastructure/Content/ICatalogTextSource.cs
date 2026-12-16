using System.Threading.Tasks;

namespace CareerXP.Infrastructure.Content
{
	public interface ICatalogTextSource
	{
		Task<string> ReadTextAsync(string path);
	}
}
