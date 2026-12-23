using System.Diagnostics;

namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// Signal message delivery service
/// Note: Signal has limited URL scheme support
/// </summary>
public class SignalDeliveryService : BaseMessageDeliveryService
{
    public override string ServiceName => "Signal";
    public override string ServiceIcon => "??";

    public override IEnumerable<string> GetConfigurationRequirements()
    {
        return Enumerable.Empty<string>();
    }

    public override Task<bool> IsAvailableAsync()
    {
        // Signal has limited URL scheme support
        // Check if Signal Desktop might be installed
        return Task.FromResult(true);
    }

    public override Task<bool> SendMessageAsync(string recipient, string encryptedMessage)
    {
        try
        {
            // Signal URLs don't support a text parameter, so the user pastes the message
            Clipboard.SetText(encryptedMessage);
            OpenChat(recipient);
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
            // Signal URLs don't support images either, so the user pastes the QR code
            using var ms = new MemoryStream(qrCodeImage);
            using var image = Image.FromStream(ms);
            Clipboard.SetImage(image);
            OpenChat(recipient);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    private static void OpenChat(string recipient)
    {
        var phoneNumber = FormatPhoneNumber(recipient);

        try
        {
            // Format: sgnl://signal.me/#p/+phonenumber
            OpenUrl($"sgnl://signal.me/#p/{phoneNumber}");
        }
        catch
        {
            // Signal app not installed, open Signal.me link instead
            OpenUrl($"https://signal.me/#p/{phoneNumber}");
        }
    }

    private static void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    private static string FormatPhoneNumber(string phoneNumber)
    {
        // Format as international number with +
        var cleaned = new string(phoneNumber.Where(c => char.IsDigit(c) || c == '+').ToArray());
        
        if (!cleaned.StartsWith('+'))
        {
            cleaned = "+" + cleaned;
        }

        return cleaned;
    }
}
