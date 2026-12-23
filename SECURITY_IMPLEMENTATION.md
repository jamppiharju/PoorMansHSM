# Security Implementation Guide

This guide explains how the security features are implemented in PoorMansHSM and how to use them effectively.

## Android Keystore Integration

### Overview
The Android Keystore system lets you store cryptographic keys in a container to make them more difficult to extract from the device. Once keys are in the keystore, they can be used for cryptographic operations with the private key material remaining non-exportable.

### Implementation Details

**File**: `src/PoorMansHSM.Maui/Platforms/Android/Services/AndroidSecureKeyStore.cs`

```csharp
// Key generation in hardware-backed keystore
public async Task<string> GenerateKeyPairAsync(string alias)
{
    var keyPairGenerator = KeyPairGenerator.GetInstance(
        KeyProperties.KeyAlgorithmRsa, 
        "AndroidKeyStore");
    
    var builder = new KeyGenParameterSpec.Builder(alias, purposes)
        .SetKeySize(2048)
        .SetDigests(KeyProperties.DigestSha256, KeyProperties.DigestSha512)
        .SetEncryptionPaddings(KeyProperties.EncryptionPaddingRsaOaep)
        .SetUserAuthenticationRequired(true)
        .Build();
    
    keyPairGenerator.Initialize(builder);
    var keyPair = keyPairGenerator.GenerateKeyPair();
    
    return Convert.ToBase64String(keyPair.Public.GetEncoded());
}
```

### Key Features
- **Hardware-Backed Storage**: Keys stored in TEE (Trusted Execution Environment) or Secure Element
- **Non-Exportable**: Private keys cannot be extracted from the device
- **Cryptographic Operations**: Performed within the secure boundary
- **Algorithm**: RSA 2048-bit with OAEP-SHA256 padding

### Unlock Before Decryption

`AndroidSecureKeyStore.DecryptAsync` shows a `BiometricPrompt` (see `UnlockPrompt.cs`). On Android 11 and later the prompt authorizes one specific `Cipher`, so each decryption needs its own unlock. Earlier versions can't combine that with the screen lock, so there the key is usable for 10 seconds after an unlock.

## Database Encryption (SQLCipher)

### Overview
SQLCipher provides transparent AES-256 encryption for SQLite databases, protecting data at rest.

### Implementation Details

**File**: `src/PoorMansHSM.Infrastructure/Data/SqlCipherHelper.cs`

```csharp
public static string GenerateDatabasePassword()
{
    var bytes = new byte[32]; // 256-bit key
    using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
    {
        rng.GetBytes(bytes);
    }
    return Convert.ToBase64String(bytes);
}
```

**File**: `src/PoorMansHSM.Maui/MauiProgram.cs`

```csharp
var dbPassword = GetOrCreateDatabasePassword();

builder.Services.AddDbContext<HsmDbContext>(options =>
{
    var connectionString = $"Data Source={dbPath};Password={dbPassword}";
    options.UseSqlite(connectionString);
});
```

### Security Configuration
- **Encryption Algorithm**: AES-256-CBC
- **Key Derivation**: PBKDF2-HMAC-SHA512
- **Iterations**: 256,000
- **Page Size**: 4096 bytes
- **Password Storage**: MAUI SecureStorage (encrypted by OS)

### Database Password Management

The database encryption password is:
1. Generated once using cryptographically secure random number generator
2. Stored in MAUI SecureStorage (platform-specific secure storage)
3. Retrieved on app startup
4. Never logged or exposed

## Security Audit Logging

### Overview
All cryptographic operations are logged to provide accountability and detect unauthorized access.

### Implementation Details

**File**: `src/PoorMansHSM.Infrastructure/Services/SecurityAuditLogger.cs`

```csharp
public async Task LogKeyGenerationAsync(string alias, bool success, string? errorMessage = null)
{
    var auditLog = new SecurityAuditLog
    {
        Alias = alias,
        Operation = "KeyGeneration",
        Success = success,
        ErrorMessage = errorMessage,
        Timestamp = DateTime.UtcNow,
        DeviceInfo = GetDeviceInfo()
    };
    
    _context.SecurityAuditLogs.Add(auditLog);
    await _context.SaveChangesAsync();
}
```

### Logged Operations
- **KeyGeneration**: New key pair created
- **Decryption**: Data decrypted with private key
- **KeyDeletion**: Key removed from storage
- **GetKeyPair**: Key metadata accessed
- **Encrypt**: Data encrypted with public key
- **ListKeys**: All keys enumerated

### Audit Log Schema

```csharp
public class SecurityAuditLog
{
    public int Id { get; set; }
    public string Alias { get; set; }          // Key identifier
    public string Operation { get; set; }      // Operation type
    public bool Success { get; set; }          // Success/failure
    public string? ErrorMessage { get; set; }  // Error details (no sensitive data)
    public DateTime Timestamp { get; set; }    // UTC timestamp
    public string? DeviceInfo { get; set; }    // Device metadata
}
```

### Querying Audit Logs

```csharp
// Get all logs for a specific key
var logs = await _auditLogger.GetAuditLogsAsync(alias: "mykey");

// Get logs within date range
var logs = await _auditLogger.GetAuditLogsAsync(
    fromDate: DateTime.UtcNow.AddDays(-7),
    toDate: DateTime.UtcNow);

// Get failed operations
var failedOps = logs.Where(l => !l.Success);
```

## Secure Key Lifecycle

### 1. Key Generation

```csharp
public async Task<KeyPair> GenerateKeyPairAsync(string alias)
{
    // Generate in Android Keystore
    var publicKey = await _secureKeyStore.GenerateKeyPairAsync(alias);
    
    // Store metadata only
    var keyPair = new KeyPair
    {
        Alias = alias,
        PublicKey = publicKey,
        PrivateKey = "STORED_IN_ANDROID_KEYSTORE", // Placeholder
        CreatedAt = DateTime.UtcNow
    };
    
    _context.KeyPairs.Add(keyPair);
    await _context.SaveChangesAsync();
    
    // Audit log
    await _auditLogger.LogKeyGenerationAsync(alias, true);
    
    return keyPair;
}
```

### 2. Key Usage (Decryption)

```csharp
public async Task<string> DecryptAsync(string alias, string encryptedData)
{
    // Verify key exists
    var keyPair = await GetKeyPairByAliasAsync(alias);
    if (keyPair == null)
    {
        throw new KeyNotFoundException($"Key '{alias}' not found");
    }
    
    // Decrypt using Android Keystore (private key never exposed)
    var decryptedData = await _secureKeyStore.DecryptAsync(alias, encryptedData);
    
    // Update last used
    keyPair.LastUsedAt = DateTime.UtcNow;
    await _context.SaveChangesAsync();
    
    // Audit log
    await _auditLogger.LogDecryptionAsync(alias, true);
    
    return decryptedData;
}
```

### 3. Secure Key Deletion

```csharp
public async Task DeleteKeyPairAsync(string alias)
{
    // Delete from Android Keystore
    await _secureKeyStore.DeleteKeyAsync(alias);
    
    // Delete metadata from database
    var keyPair = await _context.KeyPairs.FirstOrDefaultAsync(kp => kp.Alias == alias);
    if (keyPair != null)
    {
        _context.KeyPairs.Remove(keyPair);
        await _context.SaveChangesAsync();
    }
    
    // Audit log
    await _auditLogger.LogKeyDeletionAsync(alias, true);
}
```

## Error Handling Best Practices

### Structured Logging

```csharp
try
{
    var result = await _secureKeyStore.DecryptAsync(alias, encryptedData);
    _logger.LogInformation("Successfully decrypted data with alias: {Alias}", alias);
    return result;
}
catch (KeyNotFoundException ex)
{
    _logger.LogWarning("Key not found: {Alias}", alias);
    await _auditLogger.LogDecryptionAsync(alias, false, "Key not found");
    throw;
}
catch (Exception ex)
{
    _logger.LogError(ex, "Decryption failed for alias: {Alias}", alias);
    await _auditLogger.LogDecryptionAsync(alias, false, ex.Message);
    throw new InvalidOperationException($"Decryption failed: {ex.Message}", ex);
}
```

### Rules for Secure Logging
1. ? **Log**: Operation type, key alias, timestamp, success/failure
2. ? **Log**: Error types and categories
3. ? **Never Log**: Private keys, decrypted data, encryption passwords
4. ? **Never Log**: Full exception stack traces with sensitive data
5. ? **Log**: Device info, user actions, authentication events

## Testing Security Implementation

### 1. Verify Android Keystore Usage

```bash
# Connect to device
adb shell

# List keys in Android Keystore
su
ls /data/misc/keystore/user_0/

# Try to read a key (should fail - binary data)
cat /data/misc/keystore/user_0/<keystore_entry>
```

### 2. Verify Database Encryption

```bash
# Pull database file
adb pull /data/data/com.poormanshsm.maui/files/hsm.db

# Try to open without password (should fail)
sqlite3 hsm.db
.tables  # Should show error or garbage

# Try to open with wrong password
sqlite3 hsm.db "PRAGMA key = 'wrongpassword';"
.tables  # Should fail
```

### 3. Test Audit Logging

```csharp
// Generate a key
await cryptoService.GenerateKeyPairAsync("test-key");

// Check audit logs
var logs = await auditLogger.GetAuditLogsAsync("test-key");
Assert.Single(logs);
Assert.Equal("KeyGeneration", logs.First().Operation);
Assert.True(logs.First().Success);
```

### 4. Test Secure Deletion

```csharp
// Create and delete a key
await cryptoService.GenerateKeyPairAsync("temp-key");
await cryptoService.DeleteKeyPairAsync("temp-key");

// Verify removal from Keystore
var exists = await secureKeyStore.KeyExistsAsync("temp-key");
Assert.False(exists);

// Verify removal from database
var keyPair = await cryptoService.GetKeyPairByAliasAsync("temp-key");
Assert.Null(keyPair);

// Verify audit trail
var logs = await auditLogger.GetAuditLogsAsync("temp-key");
Assert.Contains(logs, l => l.Operation == "KeyDeletion");
```

## Performance Considerations

### Android Keystore Operations
- **Key Generation**: ~100-500ms (hardware-dependent)
- **Decryption**: ~50-200ms (hardware-dependent)
- **Key Retrieval**: <10ms

### Database Operations (Encrypted)
- **Encryption Overhead**: ~5-10% compared to unencrypted SQLite
- **Query Performance**: Minimal impact due to page-level encryption
- **Connection Opening**: ~50-100ms (password verification)

### Optimization Tips
1. Cache public keys in memory for encryption operations
2. Reuse database contexts where appropriate
3. Consider connection pooling for high-frequency operations
4. Batch audit log writes during high activity

## Security Checklist for Production

- [x] Enable user authentication for keystore access (`SetUserAuthenticationRequired(true)`)
- [ ] Implement key rotation policies (e.g., yearly)
- [ ] Set up audit log monitoring and alerting
- [ ] Implement rate limiting for decryption operations
- [ ] Add root detection and warning
- [ ] Implement remote attestation (SafetyNet/Play Integrity)
- [ ] Set up secure audit log export mechanism
- [ ] Test on multiple Android versions (API 21+)
- [ ] Perform penetration testing
- [ ] Code review by security expert
- [ ] Document incident response procedures
- [ ] Implement secure key backup/recovery process

## Troubleshooting

### "Key not found in Keystore"
- Keystore entries may be deleted if user changes lock screen security
- Implement key recovery or regeneration flow
- Check if app data was cleared

### "Database is encrypted or is not a database"
- Database password may have changed or been lost
- Backup/restore may have corrupted password in SecureStorage
- Consider implementing database recovery mechanism

### Performance Issues
- Monitor audit log table size (implement log rotation)
- Check for Keystore fragmentation on old devices
- Profile database query performance

### Audit Log Missing Entries
- Check for exceptions in audit logging (non-blocking failures)
- Verify database writes are completing
- Check disk space availability

## References

- [Android Keystore Documentation](https://developer.android.com/training/articles/keystore)
- [SQLCipher Documentation](https://www.zetetic.net/sqlcipher/)
- [OWASP Mobile Security](https://owasp.org/www-project-mobile-security/)
- [.NET MAUI SecureStorage](https://docs.microsoft.com/en-us/dotnet/maui/platform-integration/storage/secure-storage)
