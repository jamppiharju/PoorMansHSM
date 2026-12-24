using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui;

public partial class SettingsPage : ContentPage
{
	private readonly IAppSettings _settings;

	public SettingsPage(IAppSettings settings)
	{
		InitializeComponent();
		_settings = settings;

		AddChoice(LevelButtons, ParanoiaLevel.LockOnly, "1. Lock the app, delete nothing");
		AddChoice(LevelButtons, ParanoiaLevel.DeleteMessages, "2. Lock and delete all messages");
		AddChoice(LevelButtons, ParanoiaLevel.DeleteEverything, "3. Lock and delete all messages, keys and contacts");
		Select(LevelButtons, _settings.ParanoiaLevel);

		AddChoice(RetentionButtons, MessageRetention.DeleteAfterReading, "Delete immediately after reading");
		AddChoice(RetentionButtons, MessageRetention.TwoHours, "2 hours");
		AddChoice(RetentionButtons, MessageRetention.OneDay, "24 hours");
		Select(RetentionButtons, _settings.MessageRetention);

#if TEST_VERSION
		PageLayout.Add(new ConnectionCheckSwitch());
#endif
	}

	private void AddChoice<T>(VerticalStackLayout group, T value, string text) where T : struct, Enum
	{
		var button = new RadioButton { Content = text, Value = value, GroupName = typeof(T).Name, MinimumHeightRequest = 48 };
		button.CheckedChanged += OnCheckedChanged;
		group.Add(button);
	}

	private static void Select<T>(VerticalStackLayout group, T value) where T : struct, Enum
	{
		foreach (var button in group.OfType<RadioButton>())
			button.IsChecked = value.Equals(button.Value);
	}

	private async void OnCheckedChanged(object? sender, CheckedChangedEventArgs e)
	{
		if (!e.Value || sender is not RadioButton button)
			return;

		if (button.Value is MessageRetention retention)
			_settings.MessageRetention = retention;
		else if (button.Value is ParanoiaLevel level && level != _settings.ParanoiaLevel)
		{
			var confirmed = level != ParanoiaLevel.DeleteEverything || await DisplayAlertAsync(
				"Delete everything?",
				"If Wi-Fi is turned on, a SIM is active or the phone gets internet, even for a moment, all your keys are deleted without asking. Messages encrypted for them can never be read again.",
				"Use this level",
				"Cancel");
			if (confirmed)
				_settings.ParanoiaLevel = level;
			else
				Select(LevelButtons, _settings.ParanoiaLevel);
		}
	}
}
