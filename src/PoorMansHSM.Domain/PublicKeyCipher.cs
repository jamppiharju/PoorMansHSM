using System.Security.Cryptography;
using System.Text;

namespace PoorMansHSM.Domain;

/// <summary>
/// Encrypts with a public key in the format that the Android Keystore exports and can decrypt
/// </summary>
public static class PublicKeyCipher
{
    // OAEP with SHA-1, the only variant that the Android Keystore supports on all versions
    private const int PaddingBytes = 42;

    /// <summary>
    /// Tells a public key apart from an encrypted message, which has the same text format
    /// </summary>
    public static bool IsPublicKey(string base64)
    {
        try
        {
            using var rsa = Import(base64);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    /// <summary>
    /// Longest message in UTF-8 bytes
    /// </summary>
    public static int GetMaxMessageBytes(string publicKey)
    {
        using var rsa = Import(publicKey);
        return rsa.KeySize / 8 - PaddingBytes;
    }

    public static string Encrypt(string publicKey, string message)
    {
        using var rsa = Import(publicKey);
        return Convert.ToBase64String(rsa.Encrypt(Encoding.UTF8.GetBytes(message), RSAEncryptionPadding.OaepSHA1));
    }

    private static RSA Import(string publicKey)
    {
        var bytes = Convert.FromBase64String(publicKey);
        var rsa = RSA.Create();
        try
        {
            rsa.ImportSubjectPublicKeyInfo(bytes, out var bytesRead);
            if (bytesRead != bytes.Length)
                throw new CryptographicException("Unexpected data after the public key");
            return rsa;
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }
}
