# PoorMansHSM

A Hardware Security Module (HSM) implementation for Android using .NET MAUI, providing secure key management and cryptographic operations on mobile devices.

## Overview

PoorMansHSM is an offline Android application that provides basic HSM functionality including:
- RSA key pair generation and storage
- Encrypted data decryption using stored private keys
- QR code scanning for cipher text input
- SQLite-based local storage with Entity Framework Core

## Architecture

The solution follows a clean architecture pattern with the following projects:

### Source Projects

- **PoorMansHSM.Domain** - Core domain entities and interfaces
  - `KeyPair` entity - Represents RSA key pairs
  - `ICryptoService` interface - Defines cryptographic operations

- **PoorMansHSM.Infrastructure** - Implementation layer
  - `CryptoService` - RSA encryption/decryption implementation
  - `HsmDbContext` - EF Core database context
  - SQLite database for persistent storage

- **PoorMansHSM.Migrations** - EF Core migrations project
  - Design-time DbContext factory
  - Database migration management

- **PoorMansHSM.Maui** - .NET MAUI Android application
  - `MainPage` - Key management and decryption UI
  - `ScanCipherPage` - QR code scanning for cipher input
  - Dependency injection setup
  - ZXing.Net.MAUI for barcode scanning

### Test Projects

- **PoorMansHSM.Domain.Tests** - Domain layer tests
- **PoorMansHSM.Infrastructure.Tests** - Infrastructure tests with EF InMemory
- **PoorMansHSM.Maui.Tests** - MAUI application tests

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 17.8+ with .NET MAUI workload (for MAUI Android development)
  - OR JetBrains Rider 2023.3+ with MAUI support
- Android SDK (installed via Visual Studio MAUI workload)

**Note:** The MAUI project requires Visual Studio or Rider with the MAUI workload properly installed. Building from command line with .NET SDK 10+ may have compatibility issues with .NET 8 MAUI projects.

## Getting Started

### Building the Solution

```bash
# Clone the repository
git clone https://github.com/jamppiharju/PoorMansHSM.git
cd PoorMansHSM

# Restore dependencies (core projects only)
dotnet restore

# Build the entire solution (excludes MAUI project from CLI)
dotnet build
```

**For MAUI Project:** Open `PoorMansHSM.sln` in Visual Studio 2022 with MAUI workload installed, then add the MAUI project back to the solution if needed, or open `src/PoorMansHSM.Maui/PoorMansHSM.Maui.csproj` directly in Visual Studio.

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test tests/PoorMansHSM.Domain.Tests
dotnet test tests/PoorMansHSM.Infrastructure.Tests
```

### Database Migrations

```bash
# Create a new migration from the Infrastructure project
cd src/PoorMansHSM.Infrastructure
dotnet ef migrations add <MigrationName> --context HsmDbContext

# Apply migrations (happens automatically in the app)
# Or manually via the Migrations project
cd ../PoorMansHSM.Migrations
dotnet run
```

### Running the MAUI App

**Using Visual Studio:**
1. Open `PoorMansHSM.sln`
2. Set `PoorMansHSM.Maui` as the startup project
3. Select an Android emulator or connected device
4. Press F5 to build and run

**Using Command Line:**
```bash
cd src/PoorMansHSM.Maui

# Build for Android
dotnet build -f net8.0-android

# Note: Deploying requires Android SDK and device/emulator setup
```

## Usage

### Generating a Key Pair

1. Launch the application
2. Enter a unique alias for your key pair
3. Tap "Generate Key Pair"
4. The key pair will be created and stored locally

### Decrypting Cipher Text

**Via QR Code:**
1. Tap "Scan QR Code"
2. Point camera at QR code containing cipher text
3. Format: `alias:base64EncryptedData`
4. Tap "Decrypt" to decrypt the data

**Via Manual Entry:**
1. Paste cipher text in the format `alias:base64EncryptedData`
2. Tap "Decrypt"

### Listing Keys

1. Tap "List All Keys" to see all stored key pairs
2. View creation and last used timestamps

## Project Structure

```
PoorMansHSM/
├── src/
│   ├── PoorMansHSM.Domain/
│   │   ├── Entities/
│   │   │   └── KeyPair.cs
│   │   └── Interfaces/
│   │       └── ICryptoService.cs
│   ├── PoorMansHSM.Infrastructure/
│   │   ├── Data/
│   │   │   ├── HsmDbContext.cs
│   │   │   └── HsmDbContextFactory.cs
│   │   └── Services/
│   │       └── CryptoService.cs
│   ├── PoorMansHSM.Migrations/
│   │   └── Program.cs
│   └── PoorMansHSM.Maui/
│       ├── MainPage.xaml
│       ├── MainPage.xaml.cs
│       ├── ScanCipherPage.xaml
│       ├── ScanCipherPage.xaml.cs
│       ├── MauiProgram.cs
│       └── Platforms/
│           └── Android/
│               └── AndroidManifest.xml
├── tests/
│   ├── PoorMansHSM.Domain.Tests/
│   ├── PoorMansHSM.Infrastructure.Tests/
│   └── PoorMansHSM.Maui.Tests/
├── PoorMansHSM.sln
└── README.md
```

## Key Dependencies

- **Microsoft.EntityFrameworkCore.Sqlite (8.0.0)** - SQLite database provider
- **ZXing.Net.Maui (0.4.0)** - QR code scanning
- **xUnit** - Testing framework
- **Moq** - Mocking framework for tests
- **Microsoft.EntityFrameworkCore.InMemory** - In-memory database for testing

## Security Considerations

✅ **Production-Ready Security Features Implemented** - See `SECURITY.md` for complete details.

### Implemented Security Features:
- ✅ **Android Keystore Integration** - Private keys stored in hardware-backed keystore
- ✅ **Database Encryption (SQLCipher)** - AES-256 encryption with PBKDF2-HMAC-SHA512
- ✅ **Secure Key Deletion** - Proper cleanup from Keystore and database
- ✅ **Error Handling and Logging** - Comprehensive logging without exposing secrets
- ✅ **Security Auditing** - Complete audit trail of all cryptographic operations

### Key Security Architecture:
- Private keys never leave the Android Keystore (hardware-backed)
- Database encrypted with password stored in SecureStorage
- All operations logged to encrypted audit trail
- Defense in depth with multiple security layers

### Additional Production Considerations:
- Enable biometric authentication for key access
- Implement key rotation policies
- Add remote attestation (SafetyNet/Play Integrity)
- Consider root detection on user devices

See `SECURITY.md` for detailed security architecture and audit recommendations.

## Development

### Adding New Migrations

```bash
cd src/PoorMansHSM.Infrastructure
dotnet ef migrations add <MigrationName> --context HsmDbContext
```

### Removing Last Migration

```bash
cd src/PoorMansHSM.Infrastructure
dotnet ef migrations remove --context HsmDbContext
```

## License

[Specify your license here]

## Contributing

[Add contribution guidelines if applicable]

## Support

For issues and questions, please use the [GitHub Issues](https://github.com/jamppiharju/PoorMansHSM/issues) page.