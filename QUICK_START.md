# Quick Start - Secure Crypto Operations

This guide shows how to use the new secure crypto services in PoorMansHSM.

## Service Injection

All services are registered in `MauiProgram.cs` and available via dependency injection:

```csharp
public class MyPage : ContentPage
{
    private readonly ICryptoService _cryptoService;
    private readonly ISecurityAuditLogger _auditLogger;
    
    public MyPage(ICryptoService cryptoService, ISecurityAuditLogger auditLogger)
    {
        _cryptoService = cryptoService;
        _auditLogger = auditLogger;
        InitializeComponent();
    }
}
```

## Common Operations

### 1. Generate a New Key Pair

```csharp
try
{
    // Generate key in Android Keystore (hardware-backed)
    var keyPair = await _cryptoService.GenerateKeyPairAsync("my-key-alias");
    
    // Private key is in Keystore, public key available in keyPair.PublicKey
    DisplayAlert("Success", $"Key generated: {keyPair.Alias}", "OK");
}
catch (InvalidOperationException ex)
{
    // Key alias already exists or generation failed
    DisplayAlert("Error", ex.Message, "OK");
}
```

### 2. Decrypt Data

```csharp
try
{
    // Format: "alias:base64EncryptedData"
    var parts = cipherText.Split(':', 2);
    var alias = parts[0];
    var encryptedData = parts[1];
    
    // Decrypt using private key in Keystore
    var plaintext = await _cryptoService.DecryptAsync(alias, encryptedData);
    
    DisplayAlert("Decrypted", plaintext, "OK");
}
catch (KeyNotFoundException)
{
    DisplayAlert("Error", "Key not found", "OK");
}
catch (Exception ex)
{
    DisplayAlert("Error", $"Decryption failed: {ex.Message}", "OK");
}
```

### 3. Encrypt Data

```csharp
try
{
    var plaintext = "Secret message";
    var alias = "my-key-alias";
    
    // Encrypt using public key
    var encrypted = await _cryptoService.EncryptAsync(alias, plaintext);
    
    // Share as: alias:encryptedData
    var cipherText = $"{alias}:{encrypted}";
    await Clipboard.SetTextAsync(cipherText);
}
catch (KeyNotFoundException)
{
    DisplayAlert("Error", "Key not found", "OK");
}
```

### 4. List All Keys

```csharp
try
{
    var keys = await _cryptoService.GetAllKeyPairsAsync();
    
    var keyList = string.Join("\n", keys.Select(k => 
        $"• {k.Alias} (Created: {k.CreatedAt:yyyy-MM-dd})"));
    
    DisplayAlert("Keys", keyList, "OK");
}
catch (Exception ex)
{
    DisplayAlert("Error", ex.Message, "OK");
}
```

### 5. Delete a Key

```csharp
try
{
    // Cast to SecureCryptoService to access DeleteKeyPairAsync
    if (_cryptoService is SecureCryptoService secureCrypto)
    {
        await secureCrypto.DeleteKeyPairAsync("my-key-alias");
        DisplayAlert("Success", "Key deleted", "OK");
    }
}
catch (Exception ex)
{
    DisplayAlert("Error", ex.Message, "OK");
}
```

### 6. View Audit Logs

```csharp
try
{
    // Get all logs for a specific key
    var logs = await _auditLogger.GetAuditLogsAsync(alias: "my-key-alias");
    
    foreach (var log in logs)
    {
        Console.WriteLine($"{log.Timestamp}: {log.Operation} - {(log.Success ? "Success" : "Failed")}");
        if (!log.Success)
        {
            Console.WriteLine($"  Error: {log.ErrorMessage}");
        }
    }
}
catch (Exception ex)
{
    DisplayAlert("Error", ex.Message, "OK");
}
```

### 7. Get Recent Failed Operations

```csharp
try
{
    var yesterday = DateTime.UtcNow.AddDays(-1);
    var logs = await _auditLogger.GetAuditLogsAsync(fromDate: yesterday);
    
    var failures = logs.Where(l => !l.Success);
    
    if (failures.Any())
    {
        var alert = string.Join("\n", failures.Select(f => 
            $"{f.Timestamp:HH:mm:ss} - {f.Operation} on {f.Alias}: {f.ErrorMessage}"));
        
        DisplayAlert("Recent Failures", alert, "OK");
    }
}
catch (Exception ex)
{
    DisplayAlert("Error", ex.Message, "OK");
}
```

## Direct Keystore Access (Advanced)

For advanced scenarios, you can inject `ISecureKeyStore` directly:

```csharp
public class AdvancedCryptoPage : ContentPage
{
    private readonly ISecureKeyStore _keyStore;
    
    public AdvancedCryptoPage(ISecureKeyStore keyStore)
    {
        _keyStore = keyStore;
        InitializeComponent();
    }
    
    private async Task CheckKeyExistsAsync(string alias)
    {
        bool exists = await _keyStore.KeyExistsAsync(alias);
        
        if (exists)
        {
            var publicKey = await _keyStore.GetPublicKeyAsync(alias);
            Console.WriteLine($"Key exists. Public key: {publicKey}");
        }
    }
    
    private async Task ListAllKeystoreKeysAsync()
    {
        var aliases = await _keyStore.GetAllKeyAliasesAsync();
        
        foreach (var alias in aliases)
        {
            Console.WriteLine($"Keystore contains: {alias}");
        }
    }
}
```

## Error Handling Best Practices

### Always handle specific exceptions:

```csharp
try
{
    var result = await _cryptoService.DecryptAsync(alias, encryptedData);
    // Use result
}
catch (KeyNotFoundException ex)
{
    // Key doesn't exist - show user-friendly message
    await DisplayAlert("Key Not Found", 
        $"No key found with alias '{alias}'. Please generate a key first.", 
        "OK");
}
catch (InvalidOperationException ex)
{
    // Crypto operation failed - possibly corrupted data
    await DisplayAlert("Decryption Failed", 
        "Unable to decrypt data. The data may be corrupted or encrypted with a different key.", 
        "OK");
    
    // Log for debugging (without sensitive data)
    Console.WriteLine($"Decryption error: {ex.Message}");
}
catch (Exception ex)
{
    // Unexpected error - log and show generic message
    await DisplayAlert("Error", 
        "An unexpected error occurred. Please try again.", 
        "OK");
    
    Console.WriteLine($"Unexpected error in decryption: {ex}");
}
```

## Security Checklist

When using the crypto services:

- ? **Always use try-catch** around crypto operations
- ? **Never log** private keys, decrypted data, or passwords
- ? **Validate input** before encryption/decryption
- ? **Use unique aliases** for each key pair
- ? **Check audit logs** periodically for suspicious activity
- ? **Handle KeyNotFoundException** gracefully
- ? **Clean up temporary data** after use
- ? **Never store** decrypted data in plaintext files
- ? **Never share** private keys or database password
- ? **Never bypass** the ICryptoService interface

## Testing Your Implementation

```csharp
public async Task TestSecureCrypto()
{
    var testAlias = "test-key-" + Guid.NewGuid();
    
    try
    {
        // 1. Generate key
        var keyPair = await _cryptoService.GenerateKeyPairAsync(testAlias);
        Assert.NotNull(keyPair);
        Assert.Equal(testAlias, keyPair.Alias);
        
        // 2. Encrypt data
        var plaintext = "Hello, World!";
        var encrypted = await _cryptoService.EncryptAsync(testAlias, plaintext);
        Assert.NotEmpty(encrypted);
        
        // 3. Decrypt data
        var decrypted = await _cryptoService.DecryptAsync(testAlias, encrypted);
        Assert.Equal(plaintext, decrypted);
        
        // 4. Check audit logs
        var logs = await _auditLogger.GetAuditLogsAsync(alias: testAlias);
        Assert.Contains(logs, l => l.Operation == "KeyGeneration");
        Assert.Contains(logs, l => l.Operation == "Encrypt");
        Assert.Contains(logs, l => l.Operation == "Decryption");
        
        Console.WriteLine("? All tests passed!");
    }
    finally
    {
        // 5. Cleanup
        if (_cryptoService is SecureCryptoService secureCrypto)
        {
            await secureCrypto.DeleteKeyPairAsync(testAlias);
        }
    }
}
```

## Performance Tips

1. **Cache public keys** if encrypting multiple times:
```csharp
private Dictionary<string, string> _publicKeyCache = new();

private async Task<string> GetCachedPublicKeyAsync(string alias)
{
    if (!_publicKeyCache.ContainsKey(alias))
    {
        var keyPair = await _cryptoService.GetKeyPairByAliasAsync(alias);
        _publicKeyCache[alias] = keyPair?.PublicKey ?? "";
    }
    return _publicKeyCache[alias];
}
```

2. **Batch operations** when possible:
```csharp
// Get all keys once, then process
var allKeys = await _cryptoService.GetAllKeyPairsAsync();
foreach (var key in allKeys)
{
    // Process each key
}
```

3. **Use async/await properly**:
```csharp
// ? Bad - blocks UI thread
var result = _cryptoService.GenerateKeyPairAsync("key").Result;

// ? Good - keeps UI responsive
var result = await _cryptoService.GenerateKeyPairAsync("key");
```

## Common Scenarios

### Scenario 1: QR Code with Encrypted Data

```csharp
// Sender
var encrypted = await _cryptoService.EncryptAsync(alias, secretMessage);
var qrContent = $"{alias}:{encrypted}";
GenerateQRCode(qrContent);

// Receiver (scanning QR)
var scannedData = barcode.Value; // "alias:encryptedData"
var parts = scannedData.Split(':', 2);
var decrypted = await _cryptoService.DecryptAsync(parts[0], parts[1]);
```

### Scenario 2: Secure File Storage

```csharp
// Encrypt and save
var fileContent = await File.ReadAllTextAsync(filePath);
var encrypted = await _cryptoService.EncryptAsync(alias, fileContent);
await File.WriteAllTextAsync(encryptedFilePath, encrypted);

// Load and decrypt
var encrypted = await File.ReadAllTextAsync(encryptedFilePath);
var decrypted = await _cryptoService.DecryptAsync(alias, encrypted);
```

### Scenario 3: Key Rotation

```csharp
var oldAlias = "key-2024";
var newAlias = "key-2025";

// Generate new key
await _cryptoService.GenerateKeyPairAsync(newAlias);

// Re-encrypt data with new key
var encrypted = await _cryptoService.DecryptAsync(oldAlias, oldEncryptedData);
var reencrypted = await _cryptoService.EncryptAsync(newAlias, encrypted);

// Delete old key
if (_cryptoService is SecureCryptoService secureCrypto)
{
    await secureCrypto.DeleteKeyPairAsync(oldAlias);
}
```

## Need Help?

- ?? See `SECURITY_IMPLEMENTATION.md` for detailed documentation
- ?? See `SECURITY.md` for security architecture
- ?? See `IMPLEMENTATION_SUMMARY.md` for technical overview
- ?? Check audit logs for troubleshooting: `await _auditLogger.GetAuditLogsAsync()`
