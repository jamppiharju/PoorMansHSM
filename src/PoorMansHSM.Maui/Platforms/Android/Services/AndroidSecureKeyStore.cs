using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using PoorMansHSM.Domain.Interfaces;
using System.Text;
using KeyProtection = PoorMansHSM.Domain.Interfaces.KeyProtection;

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
    private const int UnlockSecondsBeforeAndroid11 = 10;

    private readonly KeyStore _keyStore;

    public AndroidSecureKeyStore()
    {
        _keyStore = KeyStore.GetInstance(AndroidKeyStore)!;
        _keyStore.Load(null);
    }

    public async Task<string> GenerateKeyPairAsync(string alias)
    {
        if (!UnlockPrompt.HasScreenLock)
            throw new InvalidOperationException("Turn on a screen lock (PIN, pattern or password) in the phone's settings first. It is what protects your keys.");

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
                    .SetUserAuthenticationRequired(true);

                if (OperatingSystem.IsAndroidVersionAtLeast(30))
                {
                    // 0 seconds: every decryption needs its own unlock
                    builder.SetUserAuthenticationParameters(0, (int)(KeyPropertiesAuthType.BiometricStrong | KeyPropertiesAuthType.DeviceCredential));
                }
                else
                {
                    builder.SetUserAuthenticationValidityDurationSeconds(UnlockSecondsBeforeAndroid11);
                }

                keyPairGenerator.Initialize(builder.Build());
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
        try
        {
            var privateKey = await Task.Run(() => GetPrivateKey(alias));
            var requiresUnlock = GetKeyInfo(privateKey).IsUserAuthenticationRequired;

            // Use standard OAEP with SHA-1 - matches .NET's RSAEncryptionPadding.OaepSHA1
            var cipher = Cipher.GetInstance(TransformationAlgorithm)!;

            if (requiresUnlock && OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                // The unlock is tied to this one decryption
                cipher.Init(CipherMode.DecryptMode, privateKey);
                await UnlockPrompt.ShowAsync("Unlock to read the message", $"Key: {alias}", cipher);
            }
            else
            {
                // Keys from earlier versions have no lock of their own, so the app asks instead
                if (requiresUnlock || UnlockPrompt.HasScreenLock)
                    await UnlockPrompt.ShowAsync("Unlock to read the message", $"Key: {alias}", cipher: null);
                cipher.Init(CipherMode.DecryptMode, privateKey);
            }

            return await Task.Run(() =>
            {
                var decryptedBytes = cipher.DoFinal(Convert.FromBase64String(encryptedData))!;
                return Encoding.UTF8.GetString(decryptedBytes);
            });
        }
        catch (KeyPermanentlyInvalidatedException ex)
        {
            throw new InvalidOperationException(
                $"The key '{alias}' stopped working when the screen lock was turned off. Create a new key.", ex);
        }
        catch (Exception ex) when (ex is GeneralSecurityException or FormatException)
        {
            throw new InvalidOperationException(
                $"The message could not be decrypted with the key '{alias}'. It may be damaged, or encrypted for an older key with the same name.", ex);
        }
    }

    public async Task<KeyProtection> GetProtectionAsync(string alias)
    {
        return await Task.Run(() =>
        {
            var info = GetKeyInfo(GetPrivateKey(alias));
            var isHardwareBacked = OperatingSystem.IsAndroidVersionAtLeast(31)
                ? info.SecurityLevel is (int)KeyStoreSecurityLevel.TrustedEnvironment
                    or (int)KeyStoreSecurityLevel.Strongbox
                    or (int)KeyStoreSecurityLevel.UnknownSecure
                : info.IsInsideSecureHardware;

            return new KeyProtection(info.IsUserAuthenticationRequired, isHardwareBacked);
        });
    }

    private IPrivateKey GetPrivateKey(string alias)
    {
        if (!_keyStore.ContainsAlias(alias))
            throw new KeyNotFoundException($"Key with alias '{alias}' not found in Android Keystore");

        return (_keyStore.GetEntry(alias, null) as KeyStore.PrivateKeyEntry)?.PrivateKey
            ?? throw new InvalidOperationException($"The key '{alias}' can no longer be used");
    }

    private static KeyInfo GetKeyInfo(IPrivateKey privateKey)
    {
        var factory = KeyFactory.GetInstance(privateKey.Algorithm!, AndroidKeyStore)!;
        return (KeyInfo)factory.GetKeySpec(privateKey, Java.Lang.Class.FromType(typeof(KeyInfo)))!;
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
