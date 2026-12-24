using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

/// <summary>
/// Enhanced crypto service with hardware-backed key storage and audit logging
/// </summary>
public class SecureCryptoService : ICryptoService
{
    private readonly HsmDbContext _context;
    private readonly ISecureKeyStore _secureKeyStore;
    private readonly INetworkGuard _networkGuard;
    private readonly ISecurityAuditLogger _auditLogger;
    private readonly ILogger<SecureCryptoService> _logger;

    public SecureCryptoService(
        HsmDbContext context,
        ISecureKeyStore secureKeyStore,
        INetworkGuard networkGuard,
        ISecurityAuditLogger auditLogger,
        ILogger<SecureCryptoService> logger)
    {
        _context = context;
        _secureKeyStore = secureKeyStore;
        _networkGuard = networkGuard;
        _auditLogger = auditLogger;
        _logger = logger;
    }

    public async Task<KeyPair> GenerateKeyPairAsync(string alias)
    {
        try
        {
            _logger.LogInformation("Generating key pair for alias: {Alias}", alias);
            _networkGuard.EnsureOffline();

            // Check if alias already exists
            var existing = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
            if (existing != null)
            {
                throw new InvalidOperationException($"Key pair with alias '{alias}' already exists");
            }

            // Generate key in Android Keystore (hardware-backed)
            var publicKey = await _secureKeyStore.GenerateKeyPairAsync(alias);

            // Creating a key takes a while. A key made after a connection must not survive the deletion.
            if (_networkGuard.Risk != ConnectionRisk.None)
            {
                await _secureKeyStore.DeleteKeyAsync(alias);
                throw new DeviceOnlineException();
            }

            // Store metadata only (not the private key) in database
            var keyPair = new KeyPair
            {
                Alias = alias,
                PublicKey = publicKey,
                PrivateKey = KeyPair.StoredInKeystore,
                CreatedAt = DateTime.UtcNow
            };

            _context.KeyPairs.Add(keyPair);
            await _context.SaveChangesAsync();

            await _auditLogger.LogKeyGenerationAsync(alias, true);
            _logger.LogInformation("Successfully generated key pair for alias: {Alias}", alias);

            return keyPair;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate key pair for alias: {Alias}", alias);
            await _auditLogger.LogKeyGenerationAsync(alias, false, ex.Message);
            throw;
        }
    }

    public async Task<KeyPair?> GetKeyPairByAliasAsync(string alias)
    {
        try
        {
            var keyPair = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
            
            if (keyPair != null)
            {
                await _auditLogger.LogKeyAccessAsync(alias, "GetKeyPair", true);
            }

            return keyPair;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving key pair for alias: {Alias}", alias);
            await _auditLogger.LogKeyAccessAsync(alias, "GetKeyPair", false, ex.Message);
            throw;
        }
    }

    public async Task<IEnumerable<KeyPair>> GetAllKeyPairsAsync()
    {
        try
        {
            var keyPairs = await _context.KeyPairs.OrderBy(kp => kp.CreatedAt).ToListAsync();
            await _auditLogger.LogKeyAccessAsync("ALL", "ListKeys", true);
            return keyPairs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all key pairs");
            await _auditLogger.LogKeyAccessAsync("ALL", "ListKeys", false, ex.Message);
            throw;
        }
    }

    public async Task<string> DecryptAsync(string alias, string encryptedData)
    {
        try
        {
            _logger.LogInformation("Decrypting data with alias: {Alias}", alias);
            _networkGuard.EnsureOffline();

            // Verify key exists in database
            var keyPair = await GetKeyPairByAliasAsync(alias);
            if (keyPair == null)
            {
                throw new KeyNotFoundException($"Key pair with alias '{alias}' not found");
            }

            // Decrypt using Android Keystore
            var decryptedData = await _secureKeyStore.DecryptAsync(alias, encryptedData);

            // The phone may have connected while the user was unlocking
            _networkGuard.EnsureOffline();

            // Update last used timestamp
            keyPair.LastUsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _auditLogger.LogDecryptionAsync(alias, true);
            _logger.LogInformation("Successfully decrypted data with alias: {Alias}", alias);

            return decryptedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Decryption failed for alias: {Alias}", alias);
            await _auditLogger.LogDecryptionAsync(alias, false, ex.Message);
            throw;
        }
    }

    public async Task<string> EncryptAsync(string alias, string data)
    {
        try
        {
            _logger.LogInformation("Encrypting data with alias: {Alias}", alias);

            var keyPair = await GetKeyPairByAliasAsync(alias);
            if (keyPair == null)
            {
                throw new KeyNotFoundException($"Key pair with alias '{alias}' not found");
            }

            var encryptedData = PublicKeyCipher.Encrypt(keyPair.PublicKey, data);

            await _auditLogger.LogKeyAccessAsync(alias, "Encrypt", true);
            _logger.LogInformation("Successfully encrypted data with alias: {Alias}", alias);

            return encryptedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Encryption failed for alias: {Alias}", alias);
            await _auditLogger.LogKeyAccessAsync(alias, "Encrypt", false, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Securely deletes a key pair from both Keystore and database
    /// </summary>
    public async Task DeleteKeyPairAsync(string alias)
    {
        try
        {
            _logger.LogInformation("Deleting key pair for alias: {Alias}", alias);

            // Delete from Android Keystore
            await _secureKeyStore.DeleteKeyAsync(alias);

            // Can't be read without the key
            await _context.SavedMessages.Where(m => m.KeyAlias == alias).ExecuteDeleteAsync();

            // Delete from database
            var keyPair = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
            if (keyPair != null)
            {
                _context.KeyPairs.Remove(keyPair);
                await _context.SaveChangesAsync();
            }

            await _auditLogger.LogKeyDeletionAsync(alias, true);
            _logger.LogInformation("Successfully deleted key pair for alias: {Alias}", alias);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete key pair for alias: {Alias}", alias);
            await _auditLogger.LogKeyDeletionAsync(alias, false, ex.Message);
            throw;
        }
    }
}
