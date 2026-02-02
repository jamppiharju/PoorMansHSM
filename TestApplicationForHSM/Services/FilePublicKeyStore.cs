using System.Text.Json;
using TestApplicationForHSM.Interfaces;

namespace TestApplicationForHSM.Services;

/// <summary>
/// File-based storage for public keys imported from HSM devices
/// </summary>
public class FilePublicKeyStore : IPublicKeyStore
{
    private readonly string _storagePath;
    private readonly string _keysFilePath;
    private Dictionary<string, PublicKeyInfo> _keys = new();

    public FilePublicKeyStore(string? storagePath = null)
    {
        _storagePath = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TestApplicationForHSM");
        
        Directory.CreateDirectory(_storagePath);
        _keysFilePath = Path.Combine(_storagePath, "public_keys.json");
        
        LoadKeys();
    }

    private void LoadKeys()
    {
        try
        {
            if (File.Exists(_keysFilePath))
            {
                var json = File.ReadAllText(_keysFilePath);
                var keys = JsonSerializer.Deserialize<List<PublicKeyInfo>>(json);
                _keys = keys?.ToDictionary(k => k.Alias, k => k) ?? new();
            }
        }
        catch
        {
            _keys = new();
        }
    }

    private void SaveKeys()
    {
        var json = JsonSerializer.Serialize(_keys.Values.ToList(), new JsonSerializerOptions 
        { 
            WriteIndented = true 
        });
        File.WriteAllText(_keysFilePath, json);
    }

    public Task SavePublicKeyAsync(string alias, string publicKeyBase64, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(alias))
            throw new ArgumentException("Alias cannot be empty", nameof(alias));

        if (string.IsNullOrWhiteSpace(publicKeyBase64))
            throw new ArgumentException("Public key cannot be empty", nameof(publicKeyBase64));

        var keyInfo = new PublicKeyInfo
        {
            Alias = alias,
            PublicKeyBase64 = publicKeyBase64,
            Description = description,
            ImportedAt = DateTime.UtcNow
        };

        _keys[alias] = keyInfo;
        SaveKeys();

        return Task.CompletedTask;
    }

    public Task<string?> GetPublicKeyAsync(string alias)
    {
        return Task.FromResult(_keys.TryGetValue(alias, out var info) ? info.PublicKeyBase64 : null);
    }

    public Task<IEnumerable<PublicKeyInfo>> GetAllPublicKeysAsync()
    {
        return Task.FromResult(_keys.Values.AsEnumerable());
    }

    public Task DeletePublicKeyAsync(string alias)
    {
        if (_keys.Remove(alias))
        {
            SaveKeys();
        }
        return Task.CompletedTask;
    }

    public Task<bool> KeyExistsAsync(string alias)
    {
        return Task.FromResult(_keys.ContainsKey(alias));
    }

    public async Task<string?> ImportFromQrCodeAsync(string qrContent)
    {
        if (string.IsNullOrWhiteSpace(qrContent))
            return null;

        // Expected format: "alias:publicKeyBase64"
        var parts = qrContent.Split(':', 2);
        if (parts.Length != 2)
            return null;

        var alias = parts[0].Trim();
        var publicKey = parts[1].Trim();

        if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(publicKey))
            return null;

        // Validate that the public key is valid Base64
        try
        {
            Convert.FromBase64String(publicKey);
        }
        catch
        {
            return null;
        }

        await SavePublicKeyAsync(alias, publicKey, $"Imported from QR code on {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        return alias;
    }

    public void UpdateLastUsed(string alias)
    {
        if (_keys.TryGetValue(alias, out var info))
        {
            info.LastUsedAt = DateTime.UtcNow;
            SaveKeys();
        }
    }
}
