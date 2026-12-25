using System;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	internal static class SessionShellElements
	{
		public static T Require<T>(VisualElement root, string name) where T : VisualElement
		{
			T element = root.Q<T>(name);

			if (element == null)
			{
				throw new InvalidOperationException("Session shell is missing element " + name);
			}

			return element;
		}

		public static VisualElement RequireClass(VisualElement root, string className)
		{
			VisualElement element = root.Q<VisualElement>(className: className);

			if (element == null)
			{
				throw new InvalidOperationException("Session shell is missing class " + className);
			}

			return element;
		}
	}
}
