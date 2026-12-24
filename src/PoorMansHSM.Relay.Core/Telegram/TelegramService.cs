using System.Security.Cryptography;
using TL;
using WTelegram;

namespace PoorMansHSM.Relay.Telegram;

public sealed class TelegramService : ITelegramService, IAsyncDisposable
{
    private const string ApiIdName = "TelegramApiId";
    private const string ApiHashName = "TelegramApiHash";
    private const string SessionKeyName = "TelegramSessionKey";

    private const int ChatLimit = 100;
    private const int MessageLimit = 100;

    // Telegram's own account, which sends sign-in codes
    private const long TelegramUserId = 777000;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly ISecretStore _secrets;
    private readonly string _sessionPath;

    // Only one operation at a time may create or remove the client, because it holds the session file open
    private readonly SemaphoreSlim _clientLock = new(1, 1);
    private Client? _client;
    private string? _newSessionKey;
    private bool _connectionLost;

    private readonly Lock _peopleLock = new();
    private readonly Dictionary<long, User> _users = [];
    private List<TelegramPerson>? _people;

    static TelegramService()
    {
        // The library logs phone numbers and codes to the console unless told otherwise
        Helpers.Log = (_, _) => { };
    }

    public TelegramService(IDevice device, ISecretStore secrets)
    {
        _secrets = secrets;
        _sessionPath = Path.Combine(device.DataDirectory, "telegram.session");
    }

    public event Action<TelegramMessage>? MessageReceived;

    public event Action? ConnectionLost;

    public bool IsSignedIn { get; private set; }

    public string? CodeDestination { get; private set; }

    public async Task<TelegramAppDetails?> GetAppDetailsAsync()
    {
        var apiHash = await _secrets.GetAsync(ApiHashName);
        return int.TryParse(await _secrets.GetAsync(ApiIdName), out var apiId) && !string.IsNullOrEmpty(apiHash)
            ? new TelegramAppDetails(apiId, apiHash)
            : null;
    }

    public Task<bool> ResumeAsync() => LockedAsync(async () =>
    {
        if (!File.Exists(_sessionPath)
            || await GetAppDetailsAsync() is not { } appDetails
            || await _secrets.GetAsync(SessionKeyName) is not { } sessionKey)
            return false;

        await GetClientAsync(appDetails, sessionKey);
        return true;
    });

    public Task<SignInStep> StartSignInAsync(TelegramAppDetails appDetails, string phoneNumber) => LockedAsync(async () =>
    {
        await RemoveSessionAsync();

        _newSessionKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await _secrets.SetAsync(ApiIdName, appDetails.ApiId.ToString());
        await _secrets.SetAsync(ApiHashName, appDetails.ApiHash);

        _client = CreateClient(appDetails, _newSessionKey);
        return await SignInAsync(phoneNumber);
    });

    public Task<SignInStep> ContinueSignInAsync(string answer) => LockedAsync(() => SignInAsync(answer));

    public Task CancelSignInAsync() => LockedAsync(async () =>
    {
        await RemoveSessionAsync();
        return true;
    });

    public Task SignOutAsync() => LockedAsync(async () =>
    {
        var client = await GetClientAsync();
        await client.Auth_LogOut().WaitAsync(Timeout);
        await RemoveSessionAsync();
        return true;
    });

    public Task<IReadOnlyList<TelegramPerson>> GetPeopleAsync(bool refresh = false) => LockedAsync(async () =>
    {
        lock (_peopleLock)
        {
            if (!refresh && !_connectionLost && _people is { } people)
                return (IReadOnlyList<TelegramPerson>)[.. people];
        }

        var client = await GetClientAsync();
        var dialogs = await client.Messages_GetDialogs(limit: ChatLimit).WaitAsync(Timeout);
        var contacts = await client.Contacts_GetContacts().WaitAsync(Timeout);

        lock (_peopleLock)
        {
            _people = ReadPeople(client.User, dialogs, contacts, _users);
            return [.. _people];
        }
    });

    public Task<IReadOnlyList<TelegramMessage>> GetMessagesAsync(TelegramPerson person) => LockedAsync(async () =>
    {
        var client = await GetClientAsync();
        var history = await client.Messages_GetHistory(GetPeer(person), limit: MessageLimit).WaitAsync(Timeout);
        return (IReadOnlyList<TelegramMessage>)[.. history.Messages.Select(ReadMessage).OfType<TelegramMessage>()];
    });

    public Task<TelegramMessage> SendAsync(TelegramPerson person, EncryptedMessage message) => LockedAsync(async () =>
    {
        var client = await GetClientAsync();
        var sent = await client.SendMessageAsync(GetPeer(person), message.Text, preview: Client.LinkPreview.Disabled).WaitAsync(Timeout);
        return new TelegramMessage(sent.id, person.Id, IsOutgoing: true, sent.date, message);
    });

    public async ValueTask DisposeAsync() => await DisposeClientAsync();

    /// <summary>
    /// Finds the people the user can write to. Groups, channels, bots and deleted accounts are left out.
    /// </summary>
    internal static List<TelegramPerson> ReadPeople(
        User self,
        Messages_DialogsBase dialogs,
        Contacts_Contacts contacts,
        Dictionary<long, User> users)
    {
        var newestMessages = dialogs.Messages
            .Select(ReadMessage)
            .OfType<TelegramMessage>()
            .Where(message => !message.IsOutgoing)
            .GroupBy(message => message.PersonId)
            .ToDictionary(group => group.Key, group => group.Max(message => message.SentAt));

        var fromChats = dialogs.Dialogs.Select(dialogs.UserOrChat).OfType<User>();
        var fromContacts = contacts.users.Values.OrderBy(GetName, StringComparer.CurrentCultureIgnoreCase);

        users.Clear();
        var people = new List<TelegramPerson>();
        foreach (var user in fromChats.Concat(fromContacts).Append(self))
        {
            if (!user.IsActive || user.IsBot || user.id == TelegramUserId || !users.TryAdd(user.id, user))
                continue;

            var isSelf = user.id == self.id;
            people.Add(new TelegramPerson(
                user.id,
                isSelf ? "Saved Messages" : GetName(user),
                user.MainUsername,
                isSelf,
                newestMessages.TryGetValue(user.id, out var received) ? received : null));
        }

        return people;
    }

    /// <summary>
    /// Returns null for everything except encrypted messages in private chats
    /// </summary>
    internal static TelegramMessage? ReadMessage(MessageBase messageBase) =>
        messageBase is Message { peer_id: PeerUser peer } message && EncryptedMessage.TryParse(message.message, out var content)
            ? new TelegramMessage(message.id, peer.user_id, message.flags.HasFlag(Message.Flags.out_), message.date, content)
            : null;

    private static string GetName(User user)
    {
        var name = $"{user.first_name} {user.last_name}".Trim();
        return name.Length > 0 ? name : user.MainUsername ?? $"User {user.id}";
    }

    private User GetPeer(TelegramPerson person)
    {
        lock (_peopleLock)
        {
            return _users.TryGetValue(person.Id, out var user)
                ? user
                : throw new RelayException("This person is no longer in your chats. Go back and choose again.");
        }
    }

    private async Task<SignInStep> SignInAsync(string answer)
    {
        var client = _client ?? throw new RelayException("The sign-in was interrupted. Start again.");

        try
        {
            var step = await client.Login(answer).WaitAsync(Timeout) switch
            {
                null => SignInStep.Done,
                "verification_code" => SignInStep.Code,
                "password" => SignInStep.Password,
                var other => throw new RelayException($"Telegram asks for something this app can't answer ({other}). Sign in once with the official Telegram app first.")
            };

            // Saved last, so that a sign-in that was never finished isn't resumed
            if (step == SignInStep.Done)
            {
                await _secrets.SetAsync(SessionKeyName, _newSessionKey!);
                IsSignedIn = true;
            }

            return step;
        }
        catch
        {
            // The library can't continue a sign-in that has failed
            await RemoveSessionAsync();
            throw;
        }
    }

    private async Task<Client> GetClientAsync()
    {
        if (await GetAppDetailsAsync() is not { } appDetails || await _secrets.GetAsync(SessionKeyName) is not { } sessionKey)
            throw new RelayException("You are signed out of Telegram. Sign in again.");

        return await GetClientAsync(appDetails, sessionKey);
    }

    /// <summary>
    /// Returns the current client, or a new one if the connection was lost
    /// </summary>
    private async Task<Client> GetClientAsync(TelegramAppDetails appDetails, string sessionKey)
    {
        if (IsSignedIn && !_connectionLost && _client is { Disconnected: false } current)
            return current;

        await DisposeClientAsync();
        _client = CreateClient(appDetails, sessionKey);
        try
        {
            await _client.LoginUserIfNeeded(reloginOnFailedResume: false).WaitAsync(Timeout);
        }
        catch
        {
            await DisposeClientAsync();
            throw;
        }

        IsSignedIn = true;
        return _client;
    }

    private Client CreateClient(TelegramAppDetails appDetails, string sessionKey)
    {
        _connectionLost = false;
        CodeDestination = null;

        var client = new Client(what => what switch
        {
            "api_id" => appDetails.ApiId.ToString(),
            "api_hash" => appDetails.ApiHash,
            "session_key" => sessionKey,
            "session_pathname" => _sessionPath,
            // Accept whoever the saved session belongs to
            "user_id" => "-1",
            // Shown in the user's list of signed-in devices
            "device_model" => "PoorMansHSM Relay",
            "app_version" => "1.0",
            // Skips Telegram's offer to add an email address
            "email" => "",
            "first_name" => throw new RelayException("There is no Telegram account for this phone number. Create one with the official Telegram app first."),
            _ => null
        })
        {
            // Longer waits are reported to the user instead of making the app look stuck
            FloodRetryThreshold = 10
        };

        client.OnUpdates += OnUpdatesAsync;
        client.OnOther += other => OnOtherAsync(client, other);
        return client;
    }

    private Task OnUpdatesAsync(UpdatesBase updates)
    {
        foreach (var update in updates.UpdateList)
        {
            if (update is UpdateNewMessage { message: var newMessage } && ReadMessage(newMessage) is { } message)
            {
                MoveToTop(message);
                MessageReceived?.Invoke(message);
            }
        }

        return Task.CompletedTask;
    }

    private Task OnOtherAsync(Client client, IObject other)
    {
        switch (other)
        {
            case Auth_SentCode sentCode:
                CodeDestination = DescribeDestination(sentCode.type);
                break;
            case ReactorError when client == _client:
                _connectionLost = true;
                ConnectionLost?.Invoke();
                break;
        }

        return Task.CompletedTask;
    }

    private static string DescribeDestination(Auth_SentCodeType type) => type switch
    {
        Auth_SentCodeTypeApp => "Telegram sent the code to your Telegram app.",
        Auth_SentCodeTypeSms => "Telegram sent the code as a text message.",
        Auth_SentCodeTypeEmailCode => "Telegram sent the code to your email.",
        _ => "Telegram sent you a code."
    };

    private void MoveToTop(TelegramMessage message)
    {
        lock (_peopleLock)
        {
            if (_people?.FindIndex(person => person.Id == message.PersonId) is not { } index)
                return;

            if (index < 0)
            {
                // Someone new: load the list again next time it is shown
                _people = null;
                return;
            }

            var person = _people[index];
            _people.RemoveAt(index);
            _people.Insert(0, person with { LastReceived = message.IsOutgoing ? null : message.SentAt });
        }
    }

    private async Task<T> LockedAsync<T>(Func<Task<T>> action)
    {
        await _clientLock.WaitAsync();
        try
        {
            return await action();
        }
        catch (Exception ex)
        {
            if (TelegramErrors.IsSignedOut(ex))
                await RemoveSessionAsync();
            else if (TelegramErrors.IsConnectionProblem(ex))
                _connectionLost = true;
            throw TelegramErrors.ToRelayException(ex);
        }
        finally
        {
            _clientLock.Release();
        }
    }

    private async Task DisposeClientAsync()
    {
        if (_client is { } client)
        {
            _client = null;
            await client.DisposeAsync();
        }
    }

    private async Task RemoveSessionAsync()
    {
        IsSignedIn = false;
        await DisposeClientAsync();
        File.Delete(_sessionPath);
        _secrets.Remove(SessionKeyName);

        lock (_peopleLock)
        {
            _people = null;
            _users.Clear();
        }
    }
}
