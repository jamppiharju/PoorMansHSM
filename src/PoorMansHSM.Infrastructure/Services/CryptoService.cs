using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

public class CryptoService : ICryptoService
{
    private readonly HsmDbContext _context;

    public CryptoService(HsmDbContext context)
    {
        _context = context;
    }

    public async Task<KeyPair> GenerateKeyPairAsync(string alias)
    {
        // Check if alias already exists
        var existing = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
        if (existing != null)
        {
            throw new InvalidOperationException($"Key pair with alias '{alias}' already exists");
        }

        using var rsa = RSA.Create(2048);
        
        var keyPair = new KeyPair
        {
            Alias = alias,
            PublicKey = Convert.ToBase64String(rsa.ExportRSAPublicKey()),
            PrivateKey = Convert.ToBase64String(rsa.ExportRSAPrivateKey()),
            CreatedAt = DateTime.UtcNow
        };

        _context.KeyPairs.Add(keyPair);
        await _context.SaveChangesAsync();

        return keyPair;
    }

    public async Task<KeyPair?> GetKeyPairByAliasAsync(string alias)
    {
        return await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
    }

    public async Task<IEnumerable<KeyPair>> GetAllKeyPairsAsync()
    {
        return await _context.KeyPairs.OrderBy(kp => kp.CreatedAt).ToListAsync();
    }

    public async Task<string> DecryptAsync(string alias, string encryptedData)
    {
        var keyPair = await GetKeyPairByAliasAsync(alias);
        if (keyPair == null)
        {
            throw new KeyNotFoundException($"Key pair with alias '{alias}' not found");
        }

        using var rsa = RSA.Create();
        rsa.ImportRSAPrivateKey(Convert.FromBase64String(keyPair.PrivateKey), out _);

        var encryptedBytes = Convert.FromBase64String(encryptedData);
        var decryptedBytes = rsa.Decrypt(encryptedBytes, RSAEncryptionPadding.OaepSHA256);

        // Update last used timestamp
        keyPair.LastUsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Encoding.UTF8.GetString(decryptedBytes);
    }

    public async Task<string> EncryptAsync(string alias, string data)
    {
        var keyPair = await GetKeyPairByAliasAsync(alias);
        if (keyPair == null)
        {
            throw new KeyNotFoundException($"Key pair with alias '{alias}' not found");
        }

        using var rsa = RSA.Create();
        rsa.ImportRSAPublicKey(Convert.FromBase64String(keyPair.PublicKey), out _);

        var dataBytes = Encoding.UTF8.GetBytes(data);
        var encryptedBytes = rsa.Encrypt(dataBytes, RSAEncryptionPadding.OaepSHA256);

        return Convert.ToBase64String(encryptedBytes);
    }

    public async Task DeleteKeyPairAsync(string alias)
    {
        var keyPair = await GetKeyPairByAliasAsync(alias);
        if (keyPair == null)
            return;

        _context.KeyPairs.Remove(keyPair);
        await _context.SaveChangesAsync();
    }
}
