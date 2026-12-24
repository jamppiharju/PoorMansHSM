using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui;

public class PreferenceSettings : IAppSettings
{
	public ParanoiaLevel ParanoiaLevel
	{
		get => Get(nameof(ParanoiaLevel), ParanoiaLevel.LockOnly);
		set => Preferences.Default.Set(nameof(ParanoiaLevel), (int)value);
	}

	public MessageRetention MessageRetention
	{
		get => Get(nameof(MessageRetention), MessageRetention.DeleteAfterReading);
		set => Preferences.Default.Set(nameof(MessageRetention), (int)value);
	}

	private static T Get<T>(string key, T defaultValue) where T : struct, Enum
	{
		var value = (T)(object)Preferences.Default.Get(key, (int)(object)defaultValue);
		return Enum.IsDefined(value) ? value : defaultValue;
	}
}
