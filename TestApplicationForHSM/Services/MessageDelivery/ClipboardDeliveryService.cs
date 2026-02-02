namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// Clipboard-based message delivery (for manual copy/paste)
/// </summary>
public class ClipboardDeliveryService : BaseMessageDeliveryService
{
    public override string ServiceName => "Clipboard";
    public override string ServiceIcon => "??";

    public override IEnumerable<string> GetConfigurationRequirements()
    {
        return Enumerable.Empty<string>();
    }

    public override Task<bool> IsAvailableAsync()
    {
        return Task.FromResult(true);
    }

    public override Task<bool> SendMessageAsync(string recipient, string encryptedMessage)
    {
        try
        {
            Clipboard.SetText(encryptedMessage);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public override Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage)
    {
        try
        {
            using var ms = new MemoryStream(qrCodeImage);
            using var image = Image.FromStream(ms);
            Clipboard.SetImage(image);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }
}
