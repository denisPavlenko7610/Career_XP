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
			Install(builder, uiStringsCsv, null);
		}

		public static void Install(ContainerBuilder builder, string uiStringsCsv, string contentStringsCsv)
		{
			if (string.IsNullOrWhiteSpace(uiStringsCsv))
			{
				throw new ArgumentException("UIStrings.csv text is required", nameof(uiStringsCsv));
			}

			CsvLocalizationProvider provider = string.IsNullOrWhiteSpace(contentStringsCsv)
				? new CsvLocalizationProvider(uiStringsCsv)
				: new CsvLocalizationProvider(uiStringsCsv, contentStringsCsv);
			builder.RegisterInstance<ILocalizationService>(new LocalizationService(provider));
		}
	}
}
