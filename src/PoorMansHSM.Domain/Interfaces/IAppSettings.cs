namespace PoorMansHSM.Domain.Interfaces;

/// <summary>
/// What happens when the phone gets a connection. Every level also locks the app.
/// </summary>
public enum ParanoiaLevel
{
    /// <summary>Default, because it can't destroy anything</summary>
    LockOnly = 0,
    DeleteMessages = 1,
    DeleteEverything = 2
}

/// <summary>
/// How long a message is kept after it has been read
/// </summary>
public enum MessageRetention
{
    DeleteAfterReading = 0,
    TwoHours = 1,
    OneDay = 2
}

public interface IAppSettings
{
    ParanoiaLevel ParanoiaLevel { get; set; }
    MessageRetention MessageRetention { get; set; }
}

public static class MessageRetentionExtensions
{
    public static TimeSpan ToTimeSpan(this MessageRetention retention) => retention switch
    {
        MessageRetention.TwoHours => TimeSpan.FromHours(2),
        MessageRetention.OneDay => TimeSpan.FromHours(24),
        _ => TimeSpan.Zero
    };
}
