using Microsoft.Extensions.Logging;
using PoorMansHSM.Relay.Telegram;
using ZXing.Net.Maui.Controls;

namespace PoorMansHSM.Relay;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseBarcodeReader();

		builder.Services.AddMauiBlazorWebView();
#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton<MauiDevice>();
		builder.Services.AddSingleton<IDevice>(services => services.GetRequiredService<MauiDevice>());
		builder.Services.AddSingleton<ISecretStore, MauiSecretStore>();
		builder.Services.AddSingleton<ITelegramService, TelegramService>();

		return builder.Build();
	}
}
