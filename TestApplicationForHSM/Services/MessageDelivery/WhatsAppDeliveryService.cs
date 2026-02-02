using System.Diagnostics;
using System.Web;

namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// WhatsApp message delivery service using WhatsApp Web URL scheme
/// </summary>
public class WhatsAppDeliveryService : BaseMessageDeliveryService
{
    public override string ServiceName => "WhatsApp";
    public override string ServiceIcon => "??";

    public override IEnumerable<string> GetConfigurationRequirements()
    {
        // WhatsApp doesn't require API configuration for basic URL scheme usage
        return Enumerable.Empty<string>();
    }

    public override Task<bool> IsAvailableAsync()
    {
        // WhatsApp Web is always available through browser
        return Task.FromResult(true);
    }

    public override Task<bool> SendMessageAsync(string recipient, string encryptedMessage)
    {
        try
        {
            // Format phone number (remove spaces, dashes, etc.)
            var phoneNumber = FormatPhoneNumber(recipient);
            
            // URL encode the message
            var encodedMessage = HttpUtility.UrlEncode(encryptedMessage);
            
            // Create WhatsApp Web URL
            var url = $"https://wa.me/{phoneNumber}?text={encodedMessage}";
            
            // Open in default browser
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
        // WhatsApp Web doesn't support direct image sending via URL
        // User would need to save the image and attach manually
        // For now, we'll just open WhatsApp with a message indicating an image needs to be attached

        try
        {
            var phoneNumber = FormatPhoneNumber(recipient);
            var message = HttpUtility.UrlEncode("[Please attach the QR code image]");
            var url = $"https://wa.me/{phoneNumber}?text={message}";
            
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

    private static string FormatPhoneNumber(string phoneNumber)
    {
        // Remove common formatting characters
        var cleaned = new string(phoneNumber.Where(c => char.IsDigit(c) || c == '+').ToArray());
        
        // Remove leading + if present (WhatsApp expects country code without +)
        if (cleaned.StartsWith('+'))
        {
            cleaned = cleaned[1..];
        }

        return cleaned;
    }
}
