using RD.Settings;

namespace CareerXP.Presentation
{
	public static class UserPreferenceKeys
	{
		public static readonly SettingKey<string> Locale = SettingKey.String("language", "en", NormalizeLocale);
		public static readonly SettingKey<float> AudioVolume = SettingKey.Float("audio.volume", 1f, NormalizeVolume);
		public static readonly SettingKey<bool> VibrationEnabled = SettingKey.Bool("haptics.vibration-enabled", true);
		public static readonly SettingKey<bool> AnimationsEnabled = SettingKey.Bool("motion.animations-enabled", true);

		private static string NormalizeLocale(string locale)
		{
			switch (locale)
			{
				case "uk":
				case "ru":
					return locale;
				default:
					return "en";
			}
		}

		private static float NormalizeVolume(float volume)
		{
			if (float.IsNaN(volume) || float.IsInfinity(volume) || volume < 0f)
			{
				return 0f;
			}

			return volume > 1f ? 1f : volume;
		}
	}
}