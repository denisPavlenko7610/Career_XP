using System;
using CareerXP.Infrastructure.Localization;
using RD.DependencyInjection;
using RD.Localization;

namespace CareerXP.Bootstrap
{
	public static class LocalizationInstaller
	{
		public static void Install(ContainerBuilder builder, string uiStringsCsv)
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
