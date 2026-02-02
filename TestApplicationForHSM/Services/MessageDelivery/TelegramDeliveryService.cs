using System.Diagnostics;
using System.Web;

namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// Telegram message delivery service using Telegram URL scheme
/// </summary>
public class TelegramDeliveryService : BaseMessageDeliveryService
{
    public override string ServiceName => "Telegram";
    public override string ServiceIcon => "??";

    public override IEnumerable<string> GetConfigurationRequirements()
    {
        // Telegram URL scheme doesn't require API configuration
        return Enumerable.Empty<string>();
    }

    public override Task<bool> IsAvailableAsync()
    {
        // Telegram Web is always available through browser
        return Task.FromResult(true);
    }

    public override Task<bool> SendMessageAsync(string recipient, string encryptedMessage)
    {
        try
        {
            // URL encode the message
            var encodedMessage = HttpUtility.UrlEncode(encryptedMessage);
            
            // Create Telegram URL (works with username or phone)
            // For username: tg://resolve?domain=username&text=message
            // For share: tg://msg_url?url=&text=message
            
            string url;
            if (recipient.StartsWith("@"))
            {
                // Username format
                var username = recipient.TrimStart('@');
                url = $"https://t.me/{username}?text={encodedMessage}";
            }
            else
            {
                // Use share link for general use
                url = $"https://t.me/share/url?url=&text={encodedMessage}";
            }
            
            // Open in default browser or Telegram app
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public override Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage)
    {
        // Telegram doesn't support direct image sending via URL scheme
        // Similar limitation to WhatsApp
        try
        {
            var message = HttpUtility.UrlEncode("[Please attach the QR code image]");
            string url;
            
            if (recipient.StartsWith("@"))
            {
                var username = recipient.TrimStart('@');
                url = $"https://t.me/{username}?text={message}";
            }
            else
            {
                url = $"https://t.me/share/url?url=&text={message}";
            }
            
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }
}
