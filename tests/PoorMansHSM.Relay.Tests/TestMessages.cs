using System.Security.Cryptography;
using PoorMansHSM.Domain;

namespace PoorMansHSM.Relay.Tests;

internal static class TestMessages
{
    private static readonly string PublicKeyData = CreatePublicKey();

    public static string PublicKey(string alias = "Ben") => AliasedPayload.Format(alias, PublicKeyData);

    public static string Encrypted(string alias = "Ben") =>
        AliasedPayload.Format(alias, PublicKeyCipher.Encrypt(PublicKeyData, "The secret is 42"));

    private static string CreatePublicKey()
    {
        using var rsa = RSA.Create(2048);
        return Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
    }
}
