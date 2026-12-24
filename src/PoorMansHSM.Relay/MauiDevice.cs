namespace PoorMansHSM.Relay;

public class MauiDevice : IDevice
{
	public event Action? Resumed;

	public string DataDirectory => FileSystem.AppDataDirectory;

	public void OnResumed() => Resumed?.Invoke();

	public Task<string?> ScanQrCodeAsync() => MainThread.InvokeOnMainThreadAsync(async () =>
	{
#if ANDROID
		if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
			throw new RelayException("The camera is off for this app. Allow it in the phone's settings, or use Paste.");
#endif

		var navigation = Application.Current!.Windows[0].Page!.Navigation;
		var page = new ScanPage();
		await navigation.PushModalAsync(page);
		try
		{
			return await page.Result;
		}
		finally
		{
			// The result can arrive on the camera's thread, and the page can already be gone
			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				if (navigation.ModalStack.Contains(page))
					await navigation.PopModalAsync();
			});
		}
	});

	public Task<string?> GetClipboardTextAsync() => MainThread.InvokeOnMainThreadAsync(Clipboard.Default.GetTextAsync);
}
