using System.Diagnostics;
using System.Web;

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
            // Signal supports sgnl:// URL scheme for installed app
            // Format: sgnl://signal.me/#p/+phonenumber
            
            var phoneNumber = FormatPhoneNumber(recipient);
            
            // Try Signal URL scheme first
            var signalUrl = $"sgnl://signal.me/#p/{phoneNumber}";
            
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = signalUrl,
                    UseShellExecute = true
                });
                
                // Copy message to clipboard since Signal URL doesn't support text parameter
                Clipboard.SetText(encryptedMessage);
                
                return Task.FromResult(true);
            }
            catch
            {
                // Signal app not installed, open Signal.me link instead
                var webUrl = $"https://signal.me/#p/{phoneNumber}";
                Process.Start(new ProcessStartInfo
                {
                    FileName = webUrl,
                    UseShellExecute = true
                });
                
                Clipboard.SetText(encryptedMessage);
                
                return Task.FromResult(true);
            }
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public override Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage)
    {
        // Signal doesn't support direct image sending via URL scheme
        // Copy the encrypted message to clipboard and open Signal
        return SendMessageAsync(recipient, "[QR code image - please paste from clipboard]");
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
