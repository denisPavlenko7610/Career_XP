using System.Collections.Generic;
using RD.ScreenNavigation;

namespace CareerXP.Presentation
{
	public interface IScreenNavigatorFactory
	{
		ScreenNavigator Create(IEnumerable<IScreen> screens);
	}
}