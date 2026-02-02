using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace PoorMansHSM.Infrastructure.Services;

/// <summary>
/// Enhanced crypto service with hardware-backed key storage and audit logging
/// </summary>
public class SecureCryptoService : ICryptoService
{
    private readonly HsmDbContext _context;
    private readonly ISecureKeyStore _secureKeyStore;
    private readonly ISecurityAuditLogger _auditLogger;
    private readonly ILogger<SecureCryptoService> _logger;

    public SecureCryptoService(
        HsmDbContext context,
        ISecureKeyStore secureKeyStore,
        ISecurityAuditLogger auditLogger,
        ILogger<SecureCryptoService> logger)
    {
        _context = context;
        _secureKeyStore = secureKeyStore;
        _auditLogger = auditLogger;
        _logger = logger;
    }

    public async Task<KeyPair> GenerateKeyPairAsync(string alias)
    {
        try
        {
            _logger.LogInformation("Generating key pair for alias: {Alias}", alias);

            // Check if alias already exists
            var existing = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
            if (existing != null)
            {
                var errorMsg = $"Key pair with alias '{alias}' already exists";
                await _auditLogger.LogKeyGenerationAsync(alias, false, errorMsg);
                throw new InvalidOperationException(errorMsg);
            }

            // Generate key in Android Keystore (hardware-backed)
            var publicKey = await _secureKeyStore.GenerateKeyPairAsync(alias);

            // Store metadata only (not the private key) in database
            var keyPair = new KeyPair
            {
                Alias = alias,
                PublicKey = publicKey,
                PrivateKey = "STORED_IN_ANDROID_KEYSTORE", // Placeholder - actual key is in Keystore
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

            // Verify key exists in database
            var keyPair = await GetKeyPairByAliasAsync(alias);
            if (keyPair == null)
            {
                var errorMsg = $"Key pair with alias '{alias}' not found";
                await _auditLogger.LogDecryptionAsync(alias, false, errorMsg);
                throw new KeyNotFoundException(errorMsg);
            }

            // Decrypt using Android Keystore
            var decryptedData = await _secureKeyStore.DecryptAsync(alias, encryptedData);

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

            // For encryption, we can use the public key from our database
            // Use OAEP with SHA-1 for compatibility with Android Keystore decryption
            // Android Keystore only supports SHA-1 for MGF1 in OAEP padding
            using var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(keyPair.PublicKey), out _);

            var dataBytes = Encoding.UTF8.GetBytes(data);
            var encryptedBytes = rsa.Encrypt(dataBytes, RSAEncryptionPadding.OaepSHA1);

            await _auditLogger.LogKeyAccessAsync(alias, "Encrypt", true);
            _logger.LogInformation("Successfully encrypted data with alias: {Alias}", alias);

            return Convert.ToBase64String(encryptedBytes);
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
