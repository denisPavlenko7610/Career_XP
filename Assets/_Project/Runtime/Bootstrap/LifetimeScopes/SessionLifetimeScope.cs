using VContainer;
using VContainer.Unity;

namespace CareerXP.Bootstrap
{
	public sealed class SessionLifetimeScope : LifetimeScope
	{
		protected override void Configure(IContainerBuilder builder)
		{
			SessionInstaller.Install(builder);
		}
	}
}
