using System.Security.Cryptography;
using System.Text;
using TestApplicationForHSM.Interfaces;

namespace TestApplicationForHSM.Services;

/// <summary>
/// Encrypts messages using stored RSA public keys
/// </summary>
public class RsaMessageEncryptor : IMessageEncryptor
{
    private readonly IPublicKeyStore _publicKeyStore;
    
    // RSA-OAEP with SHA1 has overhead of 42 bytes for 2048-bit key
    // Max plaintext = (2048/8) - 42 = 214 bytes
    public int MaxMessageLength => 214;

    public RsaMessageEncryptor(IPublicKeyStore publicKeyStore)
    {
        _publicKeyStore = publicKeyStore;
    }

    public async Task<string> EncryptMessageAsync(string alias, string plainText)
    {
        var (isValid, errorMessage) = await ValidateMessageAsync(alias, plainText);
        if (!isValid)
        {
            throw new InvalidOperationException(errorMessage);
        }

        var publicKeyBase64 = await _publicKeyStore.GetPublicKeyAsync(alias);
        if (publicKeyBase64 == null)
        {
            throw new KeyNotFoundException($"Public key with alias '{alias}' not found");
        }

        using var rsa = RSA.Create();
        
        // Try to import as X.509 SubjectPublicKeyInfo first (Android Keystore format)
        var publicKeyBytes = Convert.FromBase64String(publicKeyBase64);
        try
        {
            rsa.ImportSubjectPublicKeyInfo(publicKeyBytes, out _);
        }
        catch
        {
            // Fall back to RSA public key format
            try
            {
                rsa.ImportRSAPublicKey(publicKeyBytes, out _);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Invalid public key format: {ex.Message}", ex);
            }
        }

        var dataBytes = Encoding.UTF8.GetBytes(plainText);
        // Use OAEP with SHA-1 for compatibility with Android Keystore
        // Android Keystore only supports SHA-1 for MGF1 in OAEP padding
        var encryptedBytes = rsa.Encrypt(dataBytes, RSAEncryptionPadding.OaepSHA1);
        var encryptedBase64 = Convert.ToBase64String(encryptedBytes);

        // Update last used timestamp
        if (_publicKeyStore is FilePublicKeyStore fileStore)
        {
            fileStore.UpdateLastUsed(alias);
        }

        return $"{alias}:{encryptedBase64}";
    }

    public async Task<(bool IsValid, string? ErrorMessage)> ValidateMessageAsync(string alias, string plainText)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            return (false, "Key alias is required");
        }

        if (string.IsNullOrEmpty(plainText))
        {
            return (false, "Message cannot be empty");
        }

        var messageBytes = Encoding.UTF8.GetBytes(plainText);
        if (messageBytes.Length > MaxMessageLength)
        {
            return (false, $"Message too long. Maximum {MaxMessageLength} bytes allowed, but message is {messageBytes.Length} bytes. Consider using shorter messages or splitting into multiple parts.");
        }

        var keyExists = await _publicKeyStore.KeyExistsAsync(alias);
        if (!keyExists)
        {
            return (false, $"Public key with alias '{alias}' not found. Please import the key first.");
        }

        return (true, null);
    }
}
