using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PoorMansHSM.Domain;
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

    static EncryptedDatabaseTests() => SQLitePCL.Batteries_V2.Init();

    private string DatabasePath => Path.Combine(_directory, "hsm.db");

    private HsmDbContext OpenDatabase(string? password = null) =>
        new(SqlCipherHelper.ConfigureEncryptedDatabase(DatabasePath, password ?? _password));

    private HsmDatabaseInitializer CreateInitializer() =>
        new(_keyStore, NullLogger<HsmDatabaseInitializer>.Instance);

    private SecureCryptoService CreateCryptoService(HsmDbContext context) =>
        new(context, _keyStore, CreateAuditLogger(context), NullLogger<SecureCryptoService>.Instance);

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

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        _keyStore.Dispose();
        Directory.Delete(_directory, recursive: true);
    }
}
