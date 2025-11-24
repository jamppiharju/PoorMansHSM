using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;
using PoorMansHSM.Infrastructure.Services;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace PoorMansHSM.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseBarcodeReader()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Configure database
		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "hsm.db");
		builder.Services.AddDbContext<HsmDbContext>(options =>
			options.UseSqlite($"Data Source={dbPath}"));

		// Register services
		builder.Services.AddScoped<ICryptoService, CryptoService>();
		
		// Register pages
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<ScanCipherPage>();

		return builder.Build();
	}
}

