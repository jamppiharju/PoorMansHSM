using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Infrastructure.Data;
using PoorMansHSM.Infrastructure.Services;

namespace PoorMansHSM.Infrastructure.Tests;

public class CryptoServiceTests : IDisposable
{
    private readonly HsmDbContext _context;
    private readonly CryptoService _cryptoService;

    public CryptoServiceTests()
    {
        var options = new DbContextOptionsBuilder<HsmDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new HsmDbContext(options);
        _cryptoService = new CryptoService(_context);
    }

    [Fact]
    public async Task GenerateKeyPairAsync_ShouldCreateNewKeyPair()
    {
        // Arrange
        var alias = "test-key";

        // Act
        var keyPair = await _cryptoService.GenerateKeyPairAsync(alias);

        // Assert
        Assert.NotNull(keyPair);
        Assert.Equal(alias, keyPair.Alias);
        Assert.NotEmpty(keyPair.PublicKey);
        Assert.NotEmpty(keyPair.PrivateKey);
        Assert.True(keyPair.CreatedAt <= DateTime.UtcNow);
        Assert.Null(keyPair.LastUsedAt);
    }

    [Fact]
    public async Task GenerateKeyPairAsync_ShouldThrowException_WhenAliasExists()
    {
        // Arrange
        var alias = "duplicate-key";
        await _cryptoService.GenerateKeyPairAsync(alias);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _cryptoService.GenerateKeyPairAsync(alias));
    }

    [Fact]
    public async Task GetKeyPairByAliasAsync_ShouldReturnKeyPair_WhenExists()
    {
        // Arrange
        var alias = "test-key";
        var created = await _cryptoService.GenerateKeyPairAsync(alias);

        // Act
        var retrieved = await _cryptoService.GetKeyPairByAliasAsync(alias);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(created.Alias, retrieved.Alias);
        Assert.Equal(created.PublicKey, retrieved.PublicKey);
    }

    [Fact]
    public async Task GetKeyPairByAliasAsync_ShouldReturnNull_WhenNotExists()
    {
        // Act
        var result = await _cryptoService.GetKeyPairByAliasAsync("non-existent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task EncryptAndDecrypt_ShouldWorkCorrectly()
    {
        // Arrange
        var alias = "test-key";
        var originalData = "Hello, World!";
        await _cryptoService.GenerateKeyPairAsync(alias);

        // Act
        var encrypted = await _cryptoService.EncryptAsync(alias, originalData);
        var decrypted = await _cryptoService.DecryptAsync(alias, encrypted);

        // Assert
        Assert.NotEqual(originalData, encrypted);
        Assert.Equal(originalData, decrypted);
    }

    [Fact]
    public async Task DecryptAsync_ShouldThrowException_WhenKeyNotFound()
    {
        // Arrange
        var encryptedData = "some-encrypted-data";

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _cryptoService.DecryptAsync("non-existent", encryptedData));
    }

    [Fact]
    public async Task DecryptAsync_ShouldUpdateLastUsedAt()
    {
        // Arrange
        var alias = "test-key";
        var originalData = "Test data";
        await _cryptoService.GenerateKeyPairAsync(alias);
        var encrypted = await _cryptoService.EncryptAsync(alias, originalData);

        // Act
        await _cryptoService.DecryptAsync(alias, encrypted);
        var keyPair = await _cryptoService.GetKeyPairByAliasAsync(alias);

        // Assert
        Assert.NotNull(keyPair);
        Assert.NotNull(keyPair.LastUsedAt);
        Assert.True(keyPair.LastUsedAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task GetAllKeyPairsAsync_ShouldReturnAllKeys()
    {
        // Arrange
        await _cryptoService.GenerateKeyPairAsync("key1");
        await _cryptoService.GenerateKeyPairAsync("key2");
        await _cryptoService.GenerateKeyPairAsync("key3");

        // Act
        var keys = await _cryptoService.GetAllKeyPairsAsync();
        var keyList = keys.ToList();

        // Assert
        Assert.Equal(3, keyList.Count);
        Assert.Contains(keyList, k => k.Alias == "key1");
        Assert.Contains(keyList, k => k.Alias == "key2");
        Assert.Contains(keyList, k => k.Alias == "key3");
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
