using System.Security.Cryptography;
using System.Text;
using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Infrastructure.Tests;

/// <summary>
/// Stands in for the Android Keystore, with the same key format and padding
/// </summary>
internal sealed class InMemorySecureKeyStore : ISecureKeyStore, IDisposable
{
    private readonly Dictionary<string, RSA> _keys = new();

    /// <summary>
    /// Aliases that exist in the key store but are not RSA key pairs
    /// </summary>
    public List<string> OtherAliases { get; } = new();

    /// <summary>
    /// Makes the next decryptions behave as if the user dismissed the unlock prompt
    /// </summary>
    public bool UserCancelsUnlock { get; set; }

    /// <summary>
    /// Runs while a key is being created
    /// </summary>
    public Action? OnGenerate { get; set; }

    public List<string> DeletedAliases { get; } = new();

    /// <summary>
    /// Runs while the user unlocks a key
    /// </summary>
    public Action? OnUnlock { get; set; }

    public Task<string> GenerateKeyPairAsync(string alias)
    {
        _keys[alias] = RSA.Create(2048);
        OnGenerate?.Invoke();
        return Task.FromResult(ExportPublicKey(alias));
    }

    public Task<string> DecryptAsync(string alias, string encryptedData)
    {
        if (UserCancelsUnlock)
            throw new OperationCanceledException();
        OnUnlock?.Invoke();

        var decrypted = _keys[alias].Decrypt(Convert.FromBase64String(encryptedData), RSAEncryptionPadding.OaepSHA1);
        return Task.FromResult(Encoding.UTF8.GetString(decrypted));
    }

    public Task<string?> GetPublicKeyAsync(string alias) =>
        Task.FromResult(_keys.ContainsKey(alias) ? ExportPublicKey(alias) : null);

    public Task<KeyProtection> GetProtectionAsync(string alias) =>
        Task.FromResult(new KeyProtection(RequiresUnlock: true, IsHardwareBacked: false));

    public Task<bool> KeyExistsAsync(string alias) => Task.FromResult(_keys.ContainsKey(alias));

    public Task DeleteKeyAsync(string alias)
    {
        _keys.Remove(alias);
        DeletedAliases.Add(alias);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> GetAllKeyAliasesAsync() =>
        Task.FromResult<IEnumerable<string>>(_keys.Keys.Concat(OtherAliases).ToList());

    public void Dispose()
    {
        foreach (var key in _keys.Values)
            key.Dispose();
    }

    private string ExportPublicKey(string alias) =>
        Convert.ToBase64String(_keys[alias].ExportSubjectPublicKeyInfo());
}
