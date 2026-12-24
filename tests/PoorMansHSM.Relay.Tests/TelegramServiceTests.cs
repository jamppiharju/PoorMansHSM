using PoorMansHSM.Relay.Telegram;
using TL;

namespace PoorMansHSM.Relay.Tests;

public class TelegramServiceTests
{
    private static readonly DateTime SentAt = new(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);

    private static readonly User Self = new() { id = 1, first_name = "Me" };

    [Fact]
    public void ReadMessage_ReadsEncryptedMessageInPrivateChat()
    {
        var text = TestMessages.Encrypted();

        var message = TelegramService.ReadMessage(CreateMessage(7, new PeerUser { user_id = 2 }, text));

        Assert.NotNull(message);
        Assert.Equal((7, 2L, false, SentAt), (message.Id, message.PersonId, message.IsOutgoing, message.SentAt));
        Assert.Equal(text, message.Content.Text);
    }

    [Fact]
    public void ReadMessage_RecognizesOwnMessage()
    {
        var message = CreateMessage(7, new PeerUser { user_id = 2 }, TestMessages.Encrypted());
        message.flags |= Message.Flags.out_;

        Assert.True(TelegramService.ReadMessage(message)!.IsOutgoing);
    }

    [Fact]
    public void ReadMessage_IgnoresOrdinaryTextAndGroups()
    {
        Assert.Null(TelegramService.ReadMessage(CreateMessage(7, new PeerUser { user_id = 2 }, "Hello")));
        Assert.Null(TelegramService.ReadMessage(CreateMessage(7, new PeerChat { chat_id = 2 }, TestMessages.Encrypted())));
        Assert.Null(TelegramService.ReadMessage(new MessageService { id = 7, peer_id = new PeerUser { user_id = 2 } }));
    }

    [Fact]
    public void ReadPeople_ListsChatsThenContactsWithoutBotsGroupsAndDuplicates()
    {
        var anna = new User { id = 2, first_name = "Anna", last_name = "Berg", username = "annab" };
        var bot = new User { id = 3, first_name = "Bot", flags = User.Flags.bot };
        var deleted = new User { id = 4, flags = User.Flags.deleted };
        var telegram = new User { id = 777000, first_name = "Telegram" };
        var ben = new User { id = 5, first_name = "Ben" };
        var dialogs = CreateDialogs([anna, bot, deleted, telegram], [CreateMessage(7, new PeerUser { user_id = 2 }, TestMessages.Encrypted())]);
        var contacts = new Contacts_Contacts { users = new() { [5] = ben, [2] = anna } };
        var users = new Dictionary<long, User>();

        var people = TelegramService.ReadPeople(Self, dialogs, contacts, users);

        Assert.Equal(
            [
                new TelegramPerson(2, "Anna Berg", "annab", false, SentAt),
                new TelegramPerson(5, "Ben", null, false, null),
                new TelegramPerson(1, "Saved Messages", null, true, null)
            ],
            people);
        Assert.Equal([1, 2, 5], users.Keys.Order());
    }

    [Theory]
    [InlineData(401, "AUTH_KEY_UNREGISTERED", 0, true, "signed out")]
    [InlineData(400, "PHONE_NUMBER_INVALID", 0, false, "country code")]
    [InlineData(420, "FLOOD_WAIT_X", 90, false, "2 minutes")]
    [InlineData(400, "SOMETHING_NEW", 0, false, "SOMETHING_NEW")]
    public void TelegramErrors_ExplainsAnswerFromTelegram(int code, string error, int seconds, bool isSignedOut, string expected)
    {
        var exception = new RpcException(code, error, seconds);

        Assert.Equal(isSignedOut, TelegramErrors.IsSignedOut(exception));
        Assert.Contains(expected, TelegramErrors.ToRelayException(exception).Message);
    }

    [Fact]
    public async Task ResumeAsync_WithoutFinishedSignIn_AsksForSignIn()
    {
        var device = new FakeDevice();
        var secrets = new FakeSecretStore();
        await secrets.SetAsync("TelegramApiId", "123");
        await secrets.SetAsync("TelegramApiHash", "0123456789abcdef0123456789abcdef");
        await File.WriteAllTextAsync(Path.Combine(device.DataDirectory, "telegram.session"), "left over");
        await using var service = new TelegramService(device, secrets);

        Assert.False(await service.ResumeAsync());
        Assert.False(service.IsSignedIn);
        Assert.Equal(123, (await service.GetAppDetailsAsync())!.ApiId);

        await service.CancelSignInAsync();
        Assert.Empty(Directory.GetFiles(device.DataDirectory));
    }

    private static Message CreateMessage(int id, Peer peer, string text) =>
        new() { id = id, peer_id = peer, message = text, date = SentAt };

    private static Messages_Dialogs CreateDialogs(User[] users, MessageBase[] messages) => new()
    {
        dialogs = [.. users.Select(user => new Dialog { peer = new PeerUser { user_id = user.id } }), new Dialog { peer = new PeerChat { chat_id = 9 } }],
        messages = messages,
        chats = new() { [9] = new TL.Chat { id = 9, title = "Group" } },
        users = users.ToDictionary(user => user.id)
    };

    private sealed class FakeDevice : IDevice
    {
        public event Action? Resumed { add { } remove { } }

        public string DataDirectory { get; } = Directory.CreateTempSubdirectory("relay-tests").FullName;

        public Task<string?> ScanQrCodeAsync() => Task.FromResult<string?>(null);

        public Task<string?> GetClipboardTextAsync() => Task.FromResult<string?>(null);
    }

    private sealed class FakeSecretStore : ISecretStore
    {
        private readonly Dictionary<string, string> _values = [];

        public Task<string?> GetAsync(string name) => Task.FromResult(_values.GetValueOrDefault(name));

        public Task SetAsync(string name, string value)
        {
            _values[name] = value;
            return Task.CompletedTask;
        }

        public void Remove(string name) => _values.Remove(name);
    }
}
