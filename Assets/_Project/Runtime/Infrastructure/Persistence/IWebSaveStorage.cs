namespace CareerXP.Infrastructure.Persistence
{
	public interface IWebSaveStorage
	{
		SaveStatus Read(out string payload);

		SaveStatus Write(string payload);

		SaveStatus Delete();
	}
}