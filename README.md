# PoorMansHSM

A Hardware Security Module (HSM) implementation for Android using .NET MAUI, providing secure key management and cryptographic operations on mobile devices. Includes a Windows Forms test application for encrypting messages.

## Overview

PoorMansHSM is an offline Android application that provides basic HSM functionality including:
- RSA key pair generation and storage in Android Keystore (hardware-backed)
- Encrypted data decryption using stored private keys
- QR code scanning for cipher text input
- QR code generation for public key sharing
- Contacts, and encrypted messages between phones as QR codes
- A lock that hides the app while the phone has a network connection
- SQLite-based local storage with Entity Framework Core and SQLCipher encryption

The solution also includes a **Windows Forms Test Application** for:
- Importing public keys from the HSM via QR code
- Encrypting messages using imported public keys
- Generating QR codes of encrypted messages
- Testing the end-to-end encryption workflow

## Architecture

The solution follows a clean architecture pattern with the following projects:

### Source Projects

- **PoorMansHSM.Domain** (.NET 9) - Core domain entities and interfaces
  - `KeyPair` entity - Represents RSA key pairs
  - `ICryptoService` interface - Defines cryptographic operations
  - `ISecureKeyStore` interface - Hardware-backed key storage abstraction

- **PoorMansHSM.Infrastructure** (.NET 9) - Implementation layer
  - `SecureCryptoService` - RSA encryption/decryption with audit logging
  - `SecurityAuditLogger` - Comprehensive security event logging
  - `HsmDbContext` - EF Core database context with SQLCipher encryption
  - SQLite database for persistent storage

- **PoorMansHSM.Migrations** (.NET 9) - EF Core migrations project
  - Design-time DbContext factory
  - Database migration management

- **PoorMansHSM.Maui** (.NET 10 Android) - .NET MAUI Android HSM application
  - `MainPage` - Scan or paste a message or public key, and lists of contacts and keys
  - `WriteMessagePage` - Write a message to a contact
  - `SealedMessagePage` - QR code with the encrypted message
  - `OnlinePage` - Replaces the app while the phone is online
  - `LockPage` - Replaces the app until the user unlocks
  - `SettingsPage` - Paranoia level and how long messages are kept
  - `AndroidNetworkGuard` - Follows the phone's network connections
  - `KeyPage` - Public key QR code, sharing and deletion
  - `MessagePage` - Decrypted message, protected from screenshots
  - `ScanCipherPage` - QR code scanning for cipher input
  - `AndroidSecureKeyStore` - Android Keystore integration
  - ZXing.Net.MAUI for barcode scanning
  - SkiaSharp for QR code generation

- **TestApplicationForHSM** (.NET 9 Windows) - Windows Forms test application
  - Import public keys via QR code (webcam, file, or clipboard)
  - Encrypt messages using RSA-OAEP
  - Generate QR codes for encrypted messages
  - Multiple delivery service integrations (clipboard, email, messaging apps)

### Test Projects

- **PoorMansHSM.Domain.Tests** - Domain layer tests
- **PoorMansHSM.Infrastructure.Tests** - Infrastructure tests with EF InMemory
- **PoorMansHSM.Maui.Tests** - MAUI application tests

## Cryptographic Details

### RSA Configuration
- **Key Size:** 2048 bits
- **Padding:** OAEP with SHA-1 (for Android Keystore compatibility)
- **Max Message Length:** 214 bytes (due to OAEP overhead)

### Why SHA-1 for OAEP?
Android Keystore hardware-backed security only supports SHA-1 for the MGF1 (Mask Generation Function) in OAEP padding. While SHA-1 has known collision vulnerabilities, these don't apply to OAEP's use case where SHA-1 is used as a random oracle, not for collision resistance. This is a secure configuration for RSA encryption.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (for Domain, Infrastructure, Tests, and Windows app)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (for MAUI project)
- Visual Studio 2022 17.8+ with:
  - .NET MAUI workload (for Android development)
  - Windows Forms workload (for test application)
- Android SDK (installed via Visual Studio MAUI workload)
- An Android 6.0 (API 23) or later device or emulator

## Getting Started

### Building the Solution

```bash
# Clone the repository
git clone https://github.com/jamppiharju/PoorMansHSM.git
cd PoorMansHSM

# Restore dependencies
dotnet restore

# Build the entire solution
dotnet build
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test tests/PoorMansHSM.Domain.Tests
dotnet test tests/PoorMansHSM.Infrastructure.Tests
```

### Running the MAUI HSM App

**Using Visual Studio:**
1. Open `PoorMansHSM.sln`
2. Set `PoorMansHSM.Maui` as the startup project
3. Select an Android emulator or connected device
4. Press F5 to build and run

### Running the Windows Test Application

**Using Visual Studio:**
1. Open `PoorMansHSM.sln`
2. Set `TestApplicationForHSM` as the startup project
3. Press F5 to build and run

**Using Command Line:**
```bash
cd TestApplicationForHSM
dotnet run
```

---

## Writing Between Phones

Phones exchange everything by scanning each other's screens. No network is needed.

1. On the recipient's phone, open a key under **"Your keys"** to show its QR code.
2. On the sender's phone, tap **"Add contact"** (or **"Scan QR code"**), scan the code and give the contact a name. This is only needed once per key.
3. Write the message and tap **"Create QR code"**. The length limit is 214 bytes, where a letter such as å takes two.
4. On the recipient's phone, tap **"Scan QR code"**, scan the message and unlock.

Compare names in person: a contact is whoever showed you the code. A message does not prove who wrote it, because anyone with the public key can write to it.

### Unlocking the app

The app asks for fingerprint, face or screen lock when it opens and every time you come back to it. Leaving the app closes whatever it showed, including an unsent draft. Decrypting a message always asks again.

### The phone must be offline

The app has no internet permission, so Android does not let it send anything itself. It also refuses to work while Wi-Fi is switched on, there is an active SIM or eSIM, or any network offers internet. What else happens is chosen under **Settings**, **Paranoia level**:

1. Lock the app and delete nothing (default)
2. Lock and delete all messages
3. Lock and delete all messages, keys and contacts. This can't be undone.

The check runs while the app is running and when it is opened. It can't tell whether the phone was online while the app was closed.

### Kept messages

**Settings**, **Keep messages** decides if a message is deleted immediately after reading (default), after 2 hours or after 24 hours. Only the encrypted text is kept. Messages do not show who sent them, so the setting applies to all. If the app is not running when the time is up, the message is deleted the next time the app opens.

### Test version

The test version has a switch that turns off the Wi-Fi and SIM check, so the app can be tried on ordinary phones. It is included in Debug builds and in Release builds made with `-p:TestVersion=true`, which are named "PoorMansHSM TEST". Don't use it for real keys.

---

## How To Use: Complete Workflow

This guide walks you through the complete process of generating keys on the Android HSM, encrypting messages on Windows, and decrypting them back on Android.

### Step 1: Create a Key on Android HSM

1. Turn on a **screen lock** (PIN, pattern or password) on the phone if it doesn't have one. The app requires it to create keys.
2. **Launch the PoorMansHSM app** on your Android device/emulator
3. Tap **"New key"** and give the key a name
   - The app generates a 2048-bit RSA key pair
   - The private key is stored in Android Keystore and can only be used after you unlock with fingerprint, face or screen lock
   - The public key is stored in the encrypted SQLite database

If you turn off the screen lock, Android makes the key unusable for good.

### Step 2: Export the Public Key via QR Code

1. The key's page opens when the key is created. You can also tap a key under **"Your keys"**.
2. The **QR code** contains only the public key, so it is safe to share:
   - Format: `alias:publicKeyBase64`
3. Tap **"Share as text"** to send the public key without a QR code

The page also shows whether the key is locked and stored in secure hardware, and lets you delete it.

### Step 3: Import the Public Key into Windows Test App

**Option A: Scan from Webcam**
1. Launch `TestApplicationForHSM` on Windows
2. Go to the **"🔑 Keys"** tab
3. Click **"📷 Scan from Webcam"**
4. Select your camera from the dropdown
5. Hold the Android device's QR code in front of the webcam
6. The QR content will be automatically detected and filled in
7. Click **"⬇️ Import Key"**

**Option B: Scan from Image File**
1. Take a screenshot of the QR code on your Android device
2. Transfer the image to your Windows PC
3. Click **"📂 Scan from File"** and select the image
4. Click **"⬇️ Import Key"**

**Option C: Scan from Clipboard**
1. Copy a screenshot of the QR code to your clipboard
2. Click **"📋 Scan from Clipboard"**
3. Click **"⬇️ Import Key"**

**Option D: Manual Entry**
1. If you have the raw key data, paste it in the format: `alias:publicKeyBase64`
2. Click **"⬇️ Import Key"**

### Step 4: Encrypt a Message on Windows

1. Go to the **"🔒 Encrypt"** tab
2. **Select the imported key** from the "Select Key" dropdown
3. **Type your message** in the text area
   - Maximum 214 bytes (shown in the byte counter)
   - Messages are encrypted using RSA-OAEP with SHA-1
4. Click **"🔐 Encrypt"**
5. The encrypted message appears in two formats:
   - **Text:** Base64-encoded cipher text with alias prefix
   - **QR Code:** Visual representation for easy scanning

### Step 5: Transfer the Encrypted Message

**Option A: QR Code (Recommended)**
1. Click **"💾 Save QR Code"** to save as PNG image
2. Display this QR code on your screen for the Android device to scan

**Option B: Copy to Clipboard**
1. Click **"📋 Copy to Clipboard"**
2. Transfer the text via email, messaging app, or file

**Option C: Direct Send (if configured)**
1. Go to the **"📤 Send"** tab
2. Select a delivery service (Email, WhatsApp, Telegram, Signal)
3. Configure the service settings if needed
4. Enter the recipient
5. Click **"📨 Send Message"** or **"📱 Send QR Code"**

### Step 6: Decrypt on Android HSM

1. Tap **"Scan QR code"** and point the camera at the encrypted message, or copy the message text (`alias:encryptedDataBase64`) and tap **"Paste"**
2. Unlock with fingerprint, face or screen lock
3. Read the message. It is hidden when you leave the app, is only kept if you chose that in the settings, and can't be captured in a screenshot.

### Complete Flow Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                     ANDROID HSM (MAUI App)                       │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────────────┐  │
│  │  Generate   │───▶│  Display    │───▶│  Public Key QR     │  │
│  │  Key Pair   │    │  Public Key │    │  (safe to share)   │  │
│  └─────────────┘    └─────────────┘    └──────────┬──────────┘  │
│                                                    │             │
│  ┌─────────────┐    ┌─────────────┐               │             │
│  │  Decrypted  │◀───│   Decrypt   │◀──────────────┼─────────┐   │
│  │  Message    │    │   Message   │               │         │   │
│  └─────────────┘    └─────────────┘               │         │   │
└───────────────────────────────────────────────────┼─────────┼───┘
                                                    │         │
                    ┌───────────────────────────────┘         │
                    ▼                                         │
┌─────────────────────────────────────────────────────────────┼───┐
│                  WINDOWS TEST APP (WinForms)                │   │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────────┐  │   │
│  │   Import    │───▶│   Encrypt   │───▶│  Encrypted QR   │──┘   │
│  │  Public Key │    │   Message   │    │  or Text        │      │
│  └─────────────┘    └─────────────┘    └─────────────────┘      │
└─────────────────────────────────────────────────────────────────┘
```

---

## Project Structure

```
PoorMansHSM/
├── src/
│   ├── PoorMansHSM.Domain/
│   │   ├── Entities/
│   │   │   └── KeyPair.cs
│   │   └── Interfaces/
│   │       ├── ICryptoService.cs
│   │       ├── ISecureKeyStore.cs
│   │       └── ISecurityAuditLogger.cs
│   ├── PoorMansHSM.Infrastructure/
│   │   ├── Data/
│   │   │   ├── HsmDbContext.cs
│   │   │   └── SqlCipherHelper.cs
│   │   └── Services/
│   │       ├── SecureCryptoService.cs
│   │       └── SecurityAuditLogger.cs
│   ├── PoorMansHSM.Migrations/
│   │   └── Program.cs
│   └── PoorMansHSM.Maui/
│       ├── MainPage.xaml(.cs)
│       ├── ScanCipherPage.xaml(.cs)
│       ├── MauiProgram.cs
│       └── Platforms/
│           └── Android/
│               ├── AndroidManifest.xml
│               └── Services/
│                   └── AndroidSecureKeyStore.cs
├── TestApplicationForHSM/
│   ├── Form1.cs (Main UI)
│   ├── Forms/
│   │   └── WebcamScannerForm.cs
│   ├── Interfaces/
│   │   ├── IPublicKeyStore.cs
│   │   ├── IMessageEncryptor.cs
│   │   ├── IQrCodeGenerator.cs
│   │   ├── IQrCodeScanner.cs
│   │   └── IMessageDeliveryService.cs
│   └── Services/
│       ├── FilePublicKeyStore.cs
│       ├── RsaMessageEncryptor.cs
│       ├── ZXingQrCodeGenerator.cs
│       ├── ZXingQrCodeScanner.cs
│       └── MessageDelivery/
│           ├── ClipboardDeliveryService.cs
│           ├── EmailDeliveryService.cs
│           ├── WhatsAppDeliveryService.cs
│           ├── TelegramDeliveryService.cs
│           └── SignalDeliveryService.cs
├── tests/
│   ├── PoorMansHSM.Domain.Tests/
│   ├── PoorMansHSM.Infrastructure.Tests/
│   └── PoorMansHSM.Maui.Tests/
├── PoorMansHSM.sln
├── README.md
└── SECURITY.md
```

## Key Dependencies

### MAUI App
- **Microsoft.EntityFrameworkCore.Sqlite** - SQLite database provider
- **SQLitePCLRaw.bundle_sqlcipher** - SQLCipher encryption
- **ZXing.Net.Maui** - QR code scanning
- **SkiaSharp** - QR code generation

### Windows Test App
- **OpenCvSharp4** - Webcam capture for QR scanning
- **ZXing.Net.Bindings.Windows.Compatibility** - QR code encoding/decoding

### Testing
- **xUnit** - Testing framework
- **Moq** - Mocking framework
- **Microsoft.EntityFrameworkCore.InMemory** - In-memory database for testing

## Security Considerations

✅ **Production-Ready Security Features Implemented** - See `SECURITY.md` for complete details.

### Implemented Security Features:
- ✅ **Android Keystore Integration** - Private keys stored in hardware-backed keystore
- ✅ **Database Encryption (SQLCipher)** - AES-256 encryption with PBKDF2-HMAC-SHA512
- ✅ **Secure Key Deletion** - Proper cleanup from Keystore and database
- ✅ **Error Handling and Logging** - Comprehensive logging without exposing secrets
- ✅ **Security Auditing** - Complete audit trail of all cryptographic operations
- ✅ **RSA-OAEP Encryption** - Secure asymmetric encryption with proper padding

### Key Security Architecture:
- Private keys never leave the Android Keystore (hardware-backed)
- Database encrypted with password stored in Android SecureStorage
- All operations logged to encrypted audit trail
- Defense in depth with multiple security layers
- Public keys can be safely shared via QR codes

### Additional Production Considerations:
- Enable biometric authentication for key access
- Implement key rotation policies
- Add remote attestation (SafetyNet/Play Integrity)
- Consider root detection on user devices

See `SECURITY.md` for detailed security architecture and audit recommendations.

## Troubleshooting

### QR Code Not Scanning
- Ensure good lighting conditions
- Hold the QR code steady and within the camera frame
- Try using "Scan from File" with a screenshot instead

### Decryption Fails with "Key not found"
- Verify the alias in the encrypted message matches a key in the HSM
- Check that you generated the key pair before trying to decrypt

### "IllegalBlockSizeException" on Android
- This indicates a padding mismatch - ensure both apps use OAEP with SHA-1
- Regenerate the key pair and re-encrypt the message

### Webcam Not Working (Windows)
- Check that no other application is using the webcam
- Try selecting a different camera from the dropdown
- Ensure webcam drivers are installed

## License

[Specify your license here]

## Contributing

[Add contribution guidelines if applicable]

## Support

For issues and questions, please use the [GitHub Issues](https://github.com/jamppiharju/PoorMansHSM/issues) page.