using System.Collections.Generic;
using CareerXP.Presentation;
using RD.ScreenNavigation;

namespace CareerXP.Bootstrap
{
	public sealed class ScreenNavigatorFactory : IScreenNavigatorFactory
	{
		public ScreenNavigator Create(IEnumerable<IScreen> screens)
		{
			return new ScreenNavigator(screens);
		}
	}
}