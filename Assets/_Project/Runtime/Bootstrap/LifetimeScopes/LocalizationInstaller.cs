using System;
using CareerXP.Infrastructure.Localization;
using RD.Localization;
using VContainer;

namespace CareerXP.Bootstrap
{
	public static class LocalizationInstaller
	{
		public static void Install(IContainerBuilder builder, string uiStringsCsv)
		{
			if (string.IsNullOrWhiteSpace(uiStringsCsv))
			{
				throw new ArgumentException("UIStrings.csv text is required", nameof(uiStringsCsv));
			}

			CsvLocalizationProvider provider = new CsvLocalizationProvider(uiStringsCsv);
			builder.RegisterInstance<ILocalizationService>(new LocalizationService(provider));
		}
	}
}
