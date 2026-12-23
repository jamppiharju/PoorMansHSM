using System.Security.Cryptography;

namespace PoorMansHSM.Domain.Tests;

public class PublicKeyCipherTests
{
    [Fact]
    public void IsPublicKey_ShouldTellKeysFromMessages()
    {
        using var rsa = RSA.Create(2048);
        var publicKey = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());

        Assert.True(PublicKeyCipher.IsPublicKey(publicKey));
        Assert.False(PublicKeyCipher.IsPublicKey(PublicKeyCipher.Encrypt(publicKey, "hej")));
        Assert.False(PublicKeyCipher.IsPublicKey("not base64!"));
    }

    [Fact]
    public void GetMaxMessageBytes_ShouldMatchWhatCanBeEncrypted()
    {
        using var rsa = RSA.Create(2048);
        var publicKey = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
        var max = PublicKeyCipher.GetMaxMessageBytes(publicKey);

        PublicKeyCipher.Encrypt(publicKey, new string('a', max));
        Assert.ThrowsAny<CryptographicException>(() => PublicKeyCipher.Encrypt(publicKey, new string('a', max + 1)));
    }
}
