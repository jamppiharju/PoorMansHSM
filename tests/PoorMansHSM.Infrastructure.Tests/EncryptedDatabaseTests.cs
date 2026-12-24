using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;
using PoorMansHSM.Infrastructure.Services;

namespace PoorMansHSM.Infrastructure.Tests;

/// <summary>
/// Tests the services the app uses against a real SQLCipher database file
/// </summary>
public class EncryptedDatabaseTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("hsm-tests").FullName;
    private readonly string _password = SqlCipherHelper.GenerateDatabasePassword();
    private readonly InMemorySecureKeyStore _keyStore = new();
    private readonly FakeNetworkGuard _networkGuard = new();
    private readonly FakeSettings _settings = new();
    private readonly FakeTime _time = new();

    static EncryptedDatabaseTests() => SQLitePCL.Batteries_V2.Init();

    private string DatabasePath => Path.Combine(_directory, "hsm.db");

    private HsmDbContext OpenDatabase(string? password = null) =>
        new(SqlCipherHelper.ConfigureEncryptedDatabase(DatabasePath, password ?? _password));

    private HsmDatabaseInitializer CreateInitializer() =>
        new(_keyStore, NullLogger<HsmDatabaseInitializer>.Instance);

    private SecureCryptoService CreateCryptoService(HsmDbContext context) =>
        new(context, _keyStore, _networkGuard, CreateAuditLogger(context), NullLogger<SecureCryptoService>.Instance);

    private MessageStore CreateMessageStore(HsmDbContext context) => new(context, _settings, _networkGuard, _time);

    private ConnectionResponder CreateResponder() =>
        new(SqlCipherHelper.ConfigureEncryptedDatabase(DatabasePath, _password), _keyStore, _settings, _networkGuard, NullLogger<ConnectionResponder>.Instance);

    private ContactService CreateContactService(HsmDbContext context) =>
        new(context, _networkGuard, CreateAuditLogger(context));

    private static SecurityAuditLogger CreateAuditLogger(HsmDbContext context) =>
        new(context, NullLogger<SecurityAuditLogger>.Instance);

    [Theory]
    [InlineData("mykey")]
    [InlineData("jobb:mail")]
    public async Task Message_ShouldRoundTrip(string keyAlias)
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync(keyAlias);

        var message = $"{keyAlias}:{await service.EncryptAsync(keyAlias, "hej åäö")}";

        Assert.True(AliasedPayload.TryParse(message, out var alias, out var data));
        Assert.Equal("hej åäö", await service.DecryptAsync(alias, data));
    }

    [Fact]
    public async Task FailedOperations_ShouldBeAuditedOnce()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync("mykey");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GenerateKeyPairAsync("mykey"));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DecryptAsync("missing", "QUJD"));

        var logs = await CreateAuditLogger(context).GetAuditLogsAsync();
        Assert.Single(logs, l => l.Alias == "mykey" && l.Operation == "KeyGeneration" && !l.Success);
        Assert.Single(logs, l => l.Alias == "missing" && l.Operation == "Decryption" && !l.Success);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Initialize_ShouldKeepDataCreatedWithoutMigrations(bool hasAuditLog)
    {
        using (var context = OpenDatabase())
        {
            context.Database.EnsureCreated();
            await context.Database.ExecuteSqlRawAsync("DROP TABLE Contacts; DROP TABLE SavedMessages"); // Not in any version without migrations
            await CreateCryptoService(context).GenerateKeyPairAsync("mykey");
            if (!hasAuditLog)
                await context.Database.ExecuteSqlRawAsync("DROP TABLE SecurityAuditLogs");
        }

        using (var context = OpenDatabase())
        {
            var initializer = CreateInitializer();
            await initializer.InitializeAsync(context);

            Assert.Null(initializer.RestoredKeyCount);
            Assert.Empty(await context.Database.GetPendingMigrationsAsync());
            Assert.Equal("mykey", (await context.KeyPairs.SingleAsync()).Alias);
            Assert.Equal(hasAuditLog ? 1 : 0, await context.SecurityAuditLogs.CountAsync());
        }

        // A second start must not try to apply anything again
        using (var context = OpenDatabase())
            await CreateInitializer().InitializeAsync(context);
    }

    [Fact]
    public void Migrations_ShouldMatchTheModel()
    {
        using var context = OpenDatabase();
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Initialize_ShouldRestoreKeys_WhenPasswordIsLost()
    {
        string encrypted;
        using (var context = OpenDatabase())
        {
            await CreateInitializer().InitializeAsync(context);
            var service = CreateCryptoService(context);
            await service.GenerateKeyPairAsync("mykey");
            encrypted = await service.EncryptAsync("mykey", "secret");
        }
        _keyStore.OtherAliases.Add("_androidx_security_master_key_");

        using (var context = OpenDatabase(SqlCipherHelper.GenerateDatabasePassword()))
        {
            var initializer = CreateInitializer();
            await initializer.InitializeAsync(context);

            Assert.Equal(1, initializer.RestoredKeyCount);
            Assert.Equal("secret", await CreateCryptoService(context).DecryptAsync("mykey", encrypted));
        }

        Assert.Single(Directory.GetFiles(_directory, "hsm.db.unreadable-*"));
    }

    [Fact]
    public async Task Initialize_ShouldCompleteAnInterruptedRestore()
    {
        // The database was replaced, but the app stopped before the keys were saved to it
        await _keyStore.GenerateKeyPairAsync("mykey");
        using (var context = OpenDatabase())
            await context.Database.MigrateAsync();

        using (var context = OpenDatabase())
        {
            await CreateInitializer().InitializeAsync(context);
            Assert.Equal("mykey", (await context.KeyPairs.SingleAsync()).Alias);
        }
    }

    [Fact]
    public async Task Decrypt_ShouldFailAndBeAudited_WhenUserCancelsUnlock()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync("mykey");
        var encrypted = await service.EncryptAsync("mykey", "secret");
        _keyStore.UserCancelsUnlock = true;

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.DecryptAsync("mykey", encrypted));

        var logs = await CreateAuditLogger(context).GetAuditLogsAsync("mykey");
        Assert.Single(logs, l => l.Operation == "Decryption" && !l.Success);
        Assert.Null((await context.KeyPairs.SingleAsync()).LastUsedAt);
    }

    [Fact]
    public async Task DeleteKeyPair_ShouldRemoveKeyForGood()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync("mykey");

        await service.DeleteKeyPairAsync("mykey");
        await CreateInitializer().InitializeAsync(context);

        Assert.Empty(await service.GetAllKeyPairsAsync());
        Assert.False(await _keyStore.KeyExistsAsync("mykey"));
    }

    [Fact]
    public async Task MessageToContact_ShouldBeReadableByTheContact()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var theirPhone = CreateCryptoService(context);
        var theirKey = await theirPhone.GenerateKeyPairAsync("jobb:mail");
        var contacts = CreateContactService(context);

        var contact = await contacts.AddAsync("Anna", theirKey.Alias, theirKey.PublicKey);
        var qrText = await contacts.EncryptMessageAsync(contact, "hej åäö");

        Assert.True(AliasedPayload.TryParse(qrText, out var alias, out var data));
        Assert.False(PublicKeyCipher.IsPublicKey(data));
        Assert.Equal("hej åäö", await theirPhone.DecryptAsync(alias, data));
    }

    [Fact]
    public async Task EncryptMessage_ShouldLimitTheLengthInBytes()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var publicKey = await _keyStore.GenerateKeyPairAsync("mykey");
        var contacts = CreateContactService(context);
        var contact = await contacts.AddAsync("Anna", "mykey", publicKey);

        await contacts.EncryptMessageAsync(contact, new string('å', 107));
        await Assert.ThrowsAsync<InvalidOperationException>(() => contacts.EncryptMessageAsync(contact, new string('å', 108)));
    }

    [Fact]
    public async Task AddContact_ShouldNotReplaceAnotherKeyWithTheSameName()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var contacts = CreateContactService(context);
        var first = await _keyStore.GenerateKeyPairAsync("first");
        var second = await _keyStore.GenerateKeyPairAsync("second");
        await contacts.AddAsync("Anna", "Work", first);

        await Assert.ThrowsAsync<InvalidOperationException>(() => contacts.AddAsync("Anna", "Work", second));
        await contacts.AddAsync("Bo", "Work", second);

        Assert.Equal(first, (await contacts.GetAllAsync())[0].PublicKey);
        Assert.Equal("Bo", (await contacts.FindByPublicKeyAsync(second))?.Name);
    }

    [Fact]
    public async Task KeysAndMessages_ShouldBeUnusable_WhenOnline()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        var key = await service.GenerateKeyPairAsync("mykey");
        var encrypted = await service.EncryptAsync("mykey", "secret");
        var contacts = CreateContactService(context);
        var contact = await contacts.AddAsync("Anna", key.Alias, key.PublicKey);

        _networkGuard.IsOnline = true;
        await Assert.ThrowsAsync<DeviceOnlineException>(() => service.DecryptAsync("mykey", encrypted));
        await Assert.ThrowsAsync<DeviceOnlineException>(() => service.GenerateKeyPairAsync("other"));
        await Assert.ThrowsAsync<DeviceOnlineException>(() => contacts.EncryptMessageAsync(contact, "secret"));

        _networkGuard.IsOnline = false;
        Assert.Equal("secret", await service.DecryptAsync("mykey", encrypted));
    }

    [Fact]
    public async Task Decrypt_ShouldNotReturnTheMessage_WhenConnectedDuringUnlock()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync("mykey");
        var encrypted = await service.EncryptAsync("mykey", "secret");
        _keyStore.OnUnlock = () => _networkGuard.IsOnline = true;

        await Assert.ThrowsAsync<DeviceOnlineException>(() => service.DecryptAsync("mykey", encrypted));
    }

    [Theory]
    [InlineData(MessageRetention.TwoHours, 2)]
    [InlineData(MessageRetention.OneDay, 24)]
    public async Task SavedMessage_ShouldBeKeptAsLongAsTheSettingSays(MessageRetention retention, int hours)
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var store = CreateMessageStore(context);
        _settings.MessageRetention = retention;

        await store.SaveAsync("mykey", "QUJD");
        _time.Now += TimeSpan.FromHours(hours) - TimeSpan.FromMinutes(1);
        await store.SaveAsync("mykey", "QUJD"); // Read again
        Assert.Equal("QUJD", Assert.Single(await store.GetAllAsync()).EncryptedData);

        _time.Now += TimeSpan.FromMinutes(1);
        Assert.Empty(await store.GetAllAsync());
        Assert.Equal(0, await context.SavedMessages.CountAsync());
    }

    [Fact]
    public async Task SavedMessages_ShouldGo_WhenTheSettingIsShortenedOrTheClockTurnedBack()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var store = CreateMessageStore(context);

        await store.SaveAsync("mykey", "QUJD");
        Assert.Equal(0, await context.SavedMessages.CountAsync()); // The default is not to keep anything

        _settings.MessageRetention = MessageRetention.OneDay;
        await store.SaveAsync("mykey", "QUJD");
        _settings.MessageRetention = MessageRetention.DeleteAfterReading;
        Assert.Empty(await store.GetAllAsync());

        _settings.MessageRetention = MessageRetention.OneDay;
        await store.SaveAsync("mykey", "QUJD");
        _time.Now -= TimeSpan.FromHours(1);
        Assert.Empty(await store.GetAllAsync());
    }

    [Theory]
    [InlineData(ParanoiaLevel.LockOnly, true, 1, 1)]
    [InlineData(ParanoiaLevel.DeleteMessages, true, 0, 1)]
    [InlineData(ParanoiaLevel.DeleteEverything, true, 0, 0)]
    [InlineData(ParanoiaLevel.DeleteEverything, false, 1, 1)]
    public async Task Connection_ShouldDeleteWhatTheLevelSays(ParanoiaLevel level, bool online, int messagesLeft, int keysLeft)
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var key = await CreateCryptoService(context).GenerateKeyPairAsync("mykey");
        await CreateContactService(context).AddAsync("Anna", "first", key.PublicKey);
        _keyStore.OtherAliases.Add("_androidx_security_master_key_");
        _settings.MessageRetention = MessageRetention.OneDay;
        await CreateMessageStore(context).SaveAsync("mykey", "QUJD");

        _settings.ParanoiaLevel = level;
        _networkGuard.IsOnline = online;
        await CreateResponder().RespondAsync();

        Assert.Equal(messagesLeft, await context.SavedMessages.CountAsync());
        Assert.Equal(keysLeft, await context.KeyPairs.CountAsync());
        Assert.Equal(keysLeft, await context.Contacts.CountAsync());
        Assert.Equal(keysLeft == 1, await _keyStore.KeyExistsAsync("mykey"));
        Assert.DoesNotContain("_androidx_security_master_key_", _keyStore.DeletedAliases);

        // Nothing comes back at the next start
        await CreateInitializer().InitializeAsync(context);
        Assert.Equal(keysLeft, await context.KeyPairs.CountAsync());
    }

    [Fact]
    public async Task GenerateKeyPair_ShouldNotLeaveAKey_WhenConnectedMeanwhile()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        _keyStore.OnGenerate = () => _networkGuard.IsOnline = true;

        await Assert.ThrowsAsync<DeviceOnlineException>(() => CreateCryptoService(context).GenerateKeyPairAsync("mykey"));

        Assert.False(await _keyStore.KeyExistsAsync("mykey"));
        Assert.Equal(0, await context.KeyPairs.CountAsync());
    }

    [Fact]
    public async Task DeleteKeyPair_ShouldDeleteItsMessages()
    {
        using var context = OpenDatabase();
        await CreateInitializer().InitializeAsync(context);
        var service = CreateCryptoService(context);
        await service.GenerateKeyPairAsync("mykey");
        _settings.MessageRetention = MessageRetention.OneDay;
        var store = CreateMessageStore(context);
        await store.SaveAsync("mykey", "QUJD");
        await store.SaveAsync("other", "QUJD");

        await service.DeleteKeyPairAsync("mykey");

        Assert.Equal("other", Assert.Single(await store.GetAllAsync()).KeyAlias);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        _keyStore.Dispose();
        Directory.Delete(_directory, recursive: true);
    }
}
