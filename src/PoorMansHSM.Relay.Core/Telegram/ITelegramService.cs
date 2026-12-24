namespace PoorMansHSM.Relay.Telegram;

/// <summary>
/// Identifies the app to Telegram. Each user creates their own at https://my.telegram.org/apps.
/// </summary>
public sealed record TelegramAppDetails(int ApiId, string ApiHash);

public enum SignInStep
{
    Phone,
    Code,
    Password,
    Done
}

/// <param name="LastReceived">When the newest message in the chat arrived, if it is an encrypted message from this person</param>
public sealed record TelegramPerson(long Id, string Name, string? Username, bool IsSelf, DateTime? LastReceived);

public sealed record TelegramMessage(int Id, long PersonId, bool IsOutgoing, DateTime SentAt, EncryptedMessage Content);

/// <summary>
/// Sends and receives encrypted messages with the user's own Telegram account.
/// Methods throw <see cref="RelayException"/> with a text for the user.
/// </summary>
public interface ITelegramService
{
    event Action<TelegramMessage>? MessageReceived;

    /// <summary>
    /// New messages no longer arrive until something is loaded again
    /// </summary>
    event Action? ConnectionLost;

    bool IsSignedIn { get; }

    /// <summary>
    /// Where Telegram sent the sign-in code
    /// </summary>
    string? CodeDestination { get; }

    Task<TelegramAppDetails?> GetAppDetailsAsync();

    /// <summary>
    /// Continues an earlier sign-in. Returns false if the user has to sign in.
    /// </summary>
    Task<bool> ResumeAsync();

    Task<SignInStep> StartSignInAsync(TelegramAppDetails appDetails, string phoneNumber);

    /// <summary>
    /// Answers the current step. Returns the same step if the answer was wrong and can be tried again.
    /// </summary>
    Task<SignInStep> ContinueSignInAsync(string answer);

    Task CancelSignInAsync();

    Task SignOutAsync();

    /// <summary>
    /// People from the user's chats and contacts, latest chat first
    /// </summary>
    Task<IReadOnlyList<TelegramPerson>> GetPeopleAsync(bool refresh = false);

    /// <summary>
    /// The encrypted messages among the latest messages in the chat
    /// </summary>
    Task<IReadOnlyList<TelegramMessage>> GetMessagesAsync(TelegramPerson person);

    Task<TelegramMessage> SendAsync(TelegramPerson person, EncryptedMessage message);
}
