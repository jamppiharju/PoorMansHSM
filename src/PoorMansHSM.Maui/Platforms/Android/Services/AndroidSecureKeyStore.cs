using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using PoorMansHSM.Domain.Interfaces;
using System.Text;

namespace PoorMansHSM.Maui.Platforms.Android.Services;

/// <summary>
/// Android Keystore implementation for hardware-backed key storage
/// </summary>
public class AndroidSecureKeyStore : ISecureKeyStore
{
    private const string AndroidKeyStore = "AndroidKeyStore";
    private const string KeyAlgorithm = "RSA";
    // Use OAEP with SHA-1 - compatible with .NET's RSAEncryptionPadding.OaepSHA1
    private const string TransformationAlgorithm = "RSA/ECB/OAEPWithSHA-1AndMGF1Padding";
    private const int KeySize = 2048;

    private readonly KeyStore _keyStore;

    public AndroidSecureKeyStore()
    {
        _keyStore = KeyStore.GetInstance(AndroidKeyStore)!;
        _keyStore.Load(null);
    }

    public async Task<string> GenerateKeyPairAsync(string alias)
    {
        return await Task.Run(() =>
        {
            try
            {
                // Delete existing key if present
                if (_keyStore.ContainsAlias(alias))
                {
                    _keyStore.DeleteEntry(alias);
                }

                // Generate key pair in Android Keystore
                var keyPairGenerator = KeyPairGenerator.GetInstance(
                    KeyProperties.KeyAlgorithmRsa, 
                    AndroidKeyStore)!;

                var purposes = KeyStorePurpose.Decrypt | KeyStorePurpose.Encrypt;
                
                var builder = new KeyGenParameterSpec.Builder(alias, purposes)
                    .SetKeySize(KeySize)
                    .SetDigests(KeyProperties.DigestSha1, KeyProperties.DigestSha256, KeyProperties.DigestSha512)
                    .SetEncryptionPaddings(KeyProperties.EncryptionPaddingRsaOaep)
                    .SetUserAuthenticationRequired(false) // Can be enabled for biometric auth
                    .Build();

                keyPairGenerator.Initialize(builder);
                var keyPair = keyPairGenerator.GenerateKeyPair()!;

                // Export public key
                var publicKey = keyPair.Public!.GetEncoded()!;
                return Convert.ToBase64String(publicKey);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to generate key pair in Android Keystore: {ex.Message}", ex);
            }
        });
    }

    public async Task<string> DecryptAsync(string alias, string encryptedData)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (!_keyStore.ContainsAlias(alias))
                {
                    throw new KeyNotFoundException($"Key with alias '{alias}' not found in Android Keystore");
                }

                var privateKeyEntry = _keyStore.GetEntry(alias, null) as KeyStore.PrivateKeyEntry;
                if (privateKeyEntry == null)
                {
                    throw new InvalidOperationException($"Key '{alias}' is not a private key entry");
                }

                // Use standard OAEP with SHA-1 - matches .NET's RSAEncryptionPadding.OaepSHA1
                var cipher = Cipher.GetInstance(TransformationAlgorithm)!;
                cipher.Init(CipherMode.DecryptMode, privateKeyEntry.PrivateKey);

                var encryptedBytes = Convert.FromBase64String(encryptedData);
                var decryptedBytes = cipher.DoFinal(encryptedBytes)!;

                return Encoding.UTF8.GetString(decryptedBytes);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                throw new InvalidOperationException($"Decryption failed: {ex.Message}", ex);
            }
        });
    }

    public async Task<string?> GetPublicKeyAsync(string alias)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (!_keyStore.ContainsAlias(alias))
                {
                    return null;
                }

                var privateKeyEntry = _keyStore.GetEntry(alias, null) as KeyStore.PrivateKeyEntry;
                if (privateKeyEntry == null)
                {
                    return null;
                }

                var publicKey = privateKeyEntry.Certificate!.PublicKey!.GetEncoded()!;
                return Convert.ToBase64String(publicKey);
            }
            catch
            {
                return null;
            }
        });
    }

    public async Task<bool> KeyExistsAsync(string alias)
    {
        return await Task.Run(() => _keyStore.ContainsAlias(alias));
    }

    public async Task DeleteKeyAsync(string alias)
    {
        await Task.Run(() =>
        {
            try
            {
                if (_keyStore.ContainsAlias(alias))
                {
                    _keyStore.DeleteEntry(alias);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to delete key '{alias}': {ex.Message}", ex);
            }
        });
    }

    public async Task<IEnumerable<string>> GetAllKeyAliasesAsync()
    {
        return await Task.Run(() =>
        {
            var aliases = new List<string>();
            var aliasEnumeration = _keyStore.Aliases();

            while (aliasEnumeration!.HasMoreElements)
            {
                var alias = aliasEnumeration.NextElement()?.ToString();
                if (!string.IsNullOrEmpty(alias))
                {
                    aliases.Add(alias);
                }
            }

            return aliases.AsEnumerable();
        });
    }
}
