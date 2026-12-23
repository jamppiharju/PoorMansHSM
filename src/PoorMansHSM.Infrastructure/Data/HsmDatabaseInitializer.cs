using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Infrastructure.Data;

/// <summary>
/// Brings the database to the current schema at startup, and replaces it if it can no longer be decrypted
/// </summary>
public class HsmDatabaseInitializer
{
    private const int SqliteNotADatabase = 26;

    private const string InitialCreateMigration = "20251124160919_InitialCreate";
    private const string AddSecurityAuditLogMigration = "20260202131552_AddSecurityAuditLog";

    private readonly ISecureKeyStore _secureKeyStore;
    private readonly ILogger<HsmDatabaseInitializer> _logger;

    public HsmDatabaseInitializer(ISecureKeyStore secureKeyStore, ILogger<HsmDatabaseInitializer> logger)
    {
        _secureKeyStore = secureKeyStore;
        _logger = logger;
    }

    /// <summary>
    /// Number of keys found in the key store if the database had to be replaced, otherwise null
    /// </summary>
    public int? RestoredKeyCount { get; private set; }

    public async Task InitializeAsync(HsmDbContext context)
    {
        var replaced = false;
        try
        {
            await MigrateAsync(context);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteNotADatabase)
        {
            // The password is gone, typically because the app data was restored from a backup.
            // Private keys live in the key store, so the key list can be rebuilt from there.
            _logger.LogWarning(ex, "The database could not be decrypted and will be replaced");

            SetAsideDatabaseFile(context);
            await MigrateAsync(context);
            replaced = true;
        }

        // Runs at every start, so that an interrupted restore is completed the next time
        var restored = await RestoreMissingKeysAsync(context);
        if (replaced)
            RestoredKeyCount = restored;
    }

    private static async Task MigrateAsync(HsmDbContext context)
    {
        await MarkExistingSchemaAsMigratedAsync(context);
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Earlier versions created the tables without recording any migrations. Records the ones
    /// that the existing tables correspond to, so that only newer migrations are applied.
    /// </summary>
    private static async Task MarkExistingSchemaAsMigratedAsync(HsmDbContext context)
    {
        var history = context.GetService<IHistoryRepository>();
        if (await history.ExistsAsync() || !await TableExistsAsync(context, "KeyPairs"))
            return;

        var applied = new List<string> { InitialCreateMigration };
        if (await TableExistsAsync(context, "SecurityAuditLogs"))
            applied.Add(AddSecurityAuditLogMigration);

        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(history.GetCreateScript());
        foreach (var migrationId in applied)
        {
            await context.Database.ExecuteSqlRawAsync(
                history.GetInsertScript(new HistoryRow(migrationId, ProductInfo.GetVersion())));
        }
        await transaction.CommitAsync();
    }

    private static async Task<bool> TableExistsAsync(HsmDbContext context, string tableName)
    {
        var count = await context.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = {tableName}")
            .SingleAsync();
        return count > 0;
    }

    private static void SetAsideDatabaseFile(HsmDbContext context)
    {
        var databasePath = context.Database.GetDbConnection().DataSource;

        context.Database.CloseConnection();
        SqliteConnection.ClearAllPools();

        var suffix = $".unreadable-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        foreach (var path in new[] { databasePath, databasePath + "-wal", databasePath + "-shm", databasePath + "-journal" })
        {
            if (File.Exists(path))
                File.Move(path, path + suffix);
        }
    }

    private async Task<int> RestoreMissingKeysAsync(HsmDbContext context)
    {
        var knownAliases = (await context.KeyPairs.Select(k => k.Alias).ToListAsync()).ToHashSet();
        var restored = 0;
        foreach (var alias in await _secureKeyStore.GetAllKeyAliasesAsync())
        {
            if (knownAliases.Contains(alias))
                continue;

            // Entries without a public key are not ours, such as the key that protects SecureStorage
            var publicKey = await _secureKeyStore.GetPublicKeyAsync(alias);
            if (publicKey == null)
                continue;

            context.KeyPairs.Add(new KeyPair
            {
                Alias = alias,
                PublicKey = publicKey,
                PrivateKey = KeyPair.StoredInKeystore,
                CreatedAt = DateTime.UtcNow // The original creation time was lost with the database
            });
            restored++;
        }

        await context.SaveChangesAsync();
        return restored;
    }
}
