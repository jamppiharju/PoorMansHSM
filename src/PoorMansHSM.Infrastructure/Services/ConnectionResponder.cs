using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

/// <summary>
/// Deletes what the chosen paranoia level says when the phone gets a connection
/// </summary>
public class ConnectionResponder
{
    private readonly DbContextOptions<HsmDbContext> _databaseOptions;
    private readonly ISecureKeyStore _secureKeyStore;
    private readonly IAppSettings _settings;
    private readonly INetworkGuard _networkGuard;
    private readonly ILogger<ConnectionResponder> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public ConnectionResponder(
        DbContextOptions<HsmDbContext> databaseOptions,
        ISecureKeyStore secureKeyStore,
        IAppSettings settings,
        INetworkGuard networkGuard,
        ILogger<ConnectionResponder> logger)
    {
        _databaseOptions = databaseOptions;
        _secureKeyStore = secureKeyStore;
        _settings = settings;
        _networkGuard = networkGuard;
        _logger = logger;
    }

    /// <summary>
    /// Does nothing if the phone is offline
    /// </summary>
    /// <returns>The level that was carried out</returns>
    public async Task<ParanoiaLevel> RespondAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var level = _networkGuard.Risk == ConnectionRisk.None ? ParanoiaLevel.LockOnly : _settings.ParanoiaLevel;
            if (level == ParanoiaLevel.LockOnly)
                return level;

            // Without the keys nothing can be read, so they go first
            if (level == ParanoiaLevel.DeleteEverything)
                await DeleteKeysAsync();

            // Not the context that the pages use, because they may be in the middle of something
            await using var context = new HsmDbContext(_databaseOptions);
            await context.SavedMessages.ExecuteDeleteAsync();
            if (level == ParanoiaLevel.DeleteEverything)
            {
                await context.KeyPairs.ExecuteDeleteAsync();
                await context.Contacts.ExecuteDeleteAsync();
                await context.SecurityAuditLogs.ExecuteDeleteAsync(); // Contains the names of the keys
            }

            return level;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task DeleteKeysAsync()
    {
        foreach (var alias in await _secureKeyStore.GetAllKeyAliasesAsync())
        {
            try
            {
                // Entries without a public key are not ours. One of them protects the database password.
                if (await _secureKeyStore.GetPublicKeyAsync(alias) != null)
                    await _secureKeyStore.DeleteKeyAsync(alias);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not delete a key, continuing with the rest");
            }
        }
    }
}
