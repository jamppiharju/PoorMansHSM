# Security Posture

This document summarizes the current security profile of the PoorMansHSM application and the hardening improvements that have been implemented.

## Current Implementation

### ? Implemented Security Features

1. **Android Keystore Integration** ?
   - RSA key pairs are now generated and stored in the Android hardware-backed Keystore
   - Private keys never leave the secure hardware enclave
   - Keys are protected by the Android operating system's security mechanisms
   - Implementation: `AndroidSecureKeyStore` service using Android Security APIs

2. **Database Encryption (SQLCipher)** ?
   - SQLite database is encrypted at rest using SQLCipher
   - Uses AES-256 encryption with PBKDF2-HMAC-SHA512 key derivation
   - Database encryption password is securely stored using MAUI SecureStorage
   - 256,000 PBKDF2 iterations for enhanced security
   - Implementation: `SqlCipherHelper` with automatic password generation

3. **Secure Key Deletion** ?
   - Keys are properly deleted from both Android Keystore and database
   - Secure cleanup prevents key material from remaining in memory
   - Implementation: `SecureCryptoService.DeleteKeyPairAsync()`

4. **Error Handling and Logging** ?
   - Comprehensive try-catch blocks with proper exception handling
   - Structured logging using Microsoft.Extensions.Logging
   - Errors are logged without exposing sensitive cryptographic material
   - All operations return meaningful error messages
   - Implementation: ILogger integration throughout all services

5. **Security Auditing** ?
   - All cryptographic operations are logged to an audit trail
   - Audit logs track: key generation, decryption, key access, and deletion
   - Each log entry includes: timestamp, operation type, success/failure, device info
   - Audit logs are stored in encrypted database
   - Implementation: `SecurityAuditLogger` service with `SecurityAuditLog` entity

6. **Unlock Before Decryption**
   - New keys require fingerprint, face or screen lock (`SetUserAuthenticationRequired(true)`)
   - Android 11 and later: every decryption needs its own unlock, enforced by the Keystore
   - Android 6 to 10: an unlock is valid for 10 seconds, enforced by the Keystore
   - Keys created by earlier versions can't be changed. The app asks for an unlock before using them, but the Keystore doesn't enforce it. The key's page says so.
   - Android makes the keys permanently unusable if the screen lock is turned off

7. **Protected Message View**
   - Decrypted messages can't be captured in screenshots or seen in the list of recent apps
   - The message is cleared when the user hides it or leaves the app

## Architecture Overview

### Key Storage
- **Private Keys**: Stored exclusively in Android Keystore (hardware-backed)
- **Public Keys**: Stored in encrypted SQLite database for quick access
- **Metadata**: Key aliases, creation timestamps, last used timestamps in database
- **Database**: Encrypted using SQLCipher with AES-256

### Service Layer
- `ISecureKeyStore`: Platform-specific hardware keystore abstraction
- `SecureCryptoService`: Enhanced crypto service with audit logging
- `SecurityAuditLogger`: Security event tracking and logging
- `SqlCipherHelper`: Database encryption configuration

### Security Flow
1. User requests key generation
2. Key pair generated in Android Keystore (hardware-backed)
3. Public key extracted and stored in encrypted database
4. Private key remains in Keystore, never exposed to application
5. All operations logged to audit trail
6. Database encrypted with password stored in SecureStorage

## Security Benefits

### Hardware-Backed Key Protection
- Private keys are generated and stored in the device's secure hardware
- Keys cannot be extracted from the Keystore
- Operations requiring private keys are performed within the secure enclave
- Protection against software-based key extraction attacks

### Defense in Depth
- **Layer 1**: Hardware-backed Keystore for private keys
- **Layer 2**: Encrypted database (SQLCipher) for metadata and public keys
- **Layer 3**: Secure storage for database encryption password
- **Layer 4**: Comprehensive audit logging
- **Layer 5**: Application-level error handling

### Compliance Ready
- Audit trails support compliance requirements
- Secure key lifecycle management (generation, usage, deletion)
- Tamper-evident logging of all cryptographic operations
- Device-level security information captured in logs

## Remaining Considerations

While the major security features have been implemented, consider these additional hardening measures for production:

1. **Key Rotation** - Implement periodic key rotation policies
2. **Remote Attestation** - Add device integrity verification (SafetyNet/Play Integrity)
3. **Audit Log Export** - Implement secure export mechanism for audit logs
4. **Rate Limiting** - Add rate limiting for decryption operations to prevent brute force
5. **Certificate Pinning** - If adding network features, implement certificate pinning
6. **Root Detection** - Detect and warn users on rooted devices
7. **Tamper Detection** - Implement application integrity checks

## Testing Security Features

To verify the security implementation:

1. **Key Storage**: Verify keys exist only in Android Keystore using `adb shell` and Keystore inspection tools
2. **Database Encryption**: Attempt to open the database file without the password - should fail
3. **Audit Logging**: Check that all operations are logged in `SecurityAuditLogs` table
4. **Secure Deletion**: Verify keys are removed from both Keystore and database
5. **Error Handling**: Test error scenarios and verify sensitive data is not leaked in logs

## Migration from Legacy Implementation

If upgrading from the previous insecure implementation:

1. Existing keys stored in the database cannot be migrated to Keystore
2. Users must regenerate their keys using the new secure implementation
3. Old database should be securely wiped after migration
4. Consider implementing a migration wizard in the UI

## Security Audit Recommendations

Before production deployment:
- Perform penetration testing on the Android application
- Review audit logs for completeness
- Verify Keystore configuration meets organizational requirements
- Test key recovery scenarios
- Validate database encryption implementation
- Review error handling for information disclosure risks

