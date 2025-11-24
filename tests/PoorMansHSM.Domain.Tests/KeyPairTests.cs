using PoorMansHSM.Domain.Entities;

namespace PoorMansHSM.Domain.Tests;

public class KeyPairTests
{
    [Fact]
    public void KeyPair_ShouldInitializeCorrectly()
    {
        // Arrange & Act
        var keyPair = new KeyPair
        {
            Id = 1,
            Alias = "test-key",
            PublicKey = "public-key-data",
            PrivateKey = "private-key-data",
            CreatedAt = DateTime.UtcNow
        };

        // Assert
        Assert.Equal(1, keyPair.Id);
        Assert.Equal("test-key", keyPair.Alias);
        Assert.Equal("public-key-data", keyPair.PublicKey);
        Assert.Equal("private-key-data", keyPair.PrivateKey);
        Assert.Null(keyPair.LastUsedAt);
    }

    [Fact]
    public void KeyPair_ShouldAllowLastUsedAtToBeSet()
    {
        // Arrange
        var keyPair = new KeyPair
        {
            Id = 1,
            Alias = "test-key",
            PublicKey = "public-key-data",
            PrivateKey = "private-key-data",
            CreatedAt = DateTime.UtcNow
        };
        var lastUsed = DateTime.UtcNow;

        // Act
        keyPair.LastUsedAt = lastUsed;

        // Assert
        Assert.Equal(lastUsed, keyPair.LastUsedAt);
    }
}
