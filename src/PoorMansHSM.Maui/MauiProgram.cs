using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;
using PoorMansHSM.Infrastructure.Services;
using SQLitePCL;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace PoorMansHSM.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// Initialize SQLCipher BEFORE any SQLite operations
		Batteries_V2.Init();
		
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseBarcodeReader()
			.ConfigureFonts(fonts =>
			{
			fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Configure logging
		builder.Logging.AddDebug();
		builder.Logging.SetMinimumLevel(LogLevel.Information);

		// Configure encrypted database
		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "hsm.db");
		
		// Get or create database encryption password (stored in Android Keystore)
		var dbPassword = GetOrCreateDatabasePassword();
		
		builder.Services.AddDbContext<HsmDbContext>(
			options => options.UseSqlite($"Data Source={dbPath};Password={dbPassword}"),
			optionsLifetime: ServiceLifetime.Singleton);

		// Register platform-specific secure key store
#if ANDROID
		builder.Services.AddSingleton<ISecureKeyStore, PoorMansHSM.Maui.Platforms.Android.Services.AndroidSecureKeyStore>();
#else
		// Fallback for other platforms (if needed)
		throw new PlatformNotSupportedException("Secure key store is only supported on Android");
#endif

		builder.Services.AddSingleton<INetworkGuard, PoorMansHSM.Maui.Platforms.Android.Services.AndroidNetworkGuard>();

		builder.Services.AddSingleton<IAppSettings, PreferenceSettings>();
		builder.Services.AddSingleton(TimeProvider.System);
		builder.Services.AddSingleton<ConnectionResponder>();

		// Register services
		builder.Services.AddSingleton<HsmDatabaseInitializer>();
		builder.Services.AddScoped<ISecurityAuditLogger, SecurityAuditLogger>();
		builder.Services.AddScoped<ICryptoService, SecureCryptoService>();
		builder.Services.AddScoped<IContactService, ContactService>();
		builder.Services.AddScoped<IMessageStore, MessageStore>();
		
		// Register pages
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<ScanCipherPage>();
		builder.Services.AddTransient<KeyPage>();
		builder.Services.AddTransient<MessagePage>();
		builder.Services.AddTransient<WriteMessagePage>();
		builder.Services.AddTransient<SealedMessagePage>();
		builder.Services.AddTransient<SettingsPage>();

		var app = builder.Build();

		// Ensure database is created and migrations are applied
		using (var scope = app.Services.CreateScope())
		{
			var dbContext = scope.ServiceProvider.GetRequiredService<HsmDbContext>();
			var initializer = scope.ServiceProvider.GetRequiredService<HsmDatabaseInitializer>();
			Task.Run(() => initializer.InitializeAsync(dbContext)).GetAwaiter().GetResult();
		}

		return app;
	}

	private static string GetOrCreateDatabasePassword()
	{
		const string passwordKey = "DatabaseEncryptionPassword";
		
		// Try to get existing password from secure storage
		try
		{
			var existingPassword = SecureStorage.Default.GetAsync(passwordKey).Result;
			if (!string.IsNullOrEmpty(existingPassword))
			{
				return existingPassword;
			}
		}
		catch
		{
			// Password doesn't exist or error reading, create new one
		}

		// Generate new password and store it securely
		var newPassword = SqlCipherHelper.GenerateDatabasePassword();
		SecureStorage.Default.SetAsync(passwordKey, newPassword).Wait();
		
		return newPassword;
	}
}

