using System.Net;
using System.Net.Mail;

namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// Email message delivery service using SMTP
/// </summary>
public class EmailDeliveryService : BaseMessageDeliveryService
{
    public override string ServiceName => "Email";
    public override string ServiceIcon => "??";

    public override IEnumerable<string> GetConfigurationRequirements()
    {
        return new[]
        {
            "SmtpServer",
            "SmtpPort",
            "SmtpUsername",
            "SmtpPassword",
            "FromAddress"
        };
    }

    public override async Task<bool> SendMessageAsync(string recipient, string encryptedMessage)
    {
        try
        {
            var smtpServer = GetSetting("SmtpServer");
            var smtpPortStr = GetSetting("SmtpPort");
            var username = GetSetting("SmtpUsername");
            var password = GetSetting("SmtpPassword");
            var fromAddress = GetSetting("FromAddress");

            if (string.IsNullOrEmpty(smtpServer) || string.IsNullOrEmpty(smtpPortStr) ||
                string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(fromAddress))
            {
                return false;
            }

            if (!int.TryParse(smtpPortStr, out var smtpPort))
            {
                return false;
            }

            using var client = new SmtpClient(smtpServer, smtpPort)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            var message = new MailMessage(fromAddress, recipient)
            {
                Subject = "Encrypted Message from PoorMansHSM",
                Body = $"""
                    You have received an encrypted message.
                    
                    To decrypt this message, scan the following with your PoorMansHSM app:
                    
                    {encryptedMessage}
                    
                    ---
                    This message was sent using PoorMansHSM Test Application.
                    """
            };

            await client.SendMailAsync(message);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public override async Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage)
    {
        try
        {
            var smtpServer = GetSetting("SmtpServer");
            var smtpPortStr = GetSetting("SmtpPort");
            var username = GetSetting("SmtpUsername");
            var password = GetSetting("SmtpPassword");
            var fromAddress = GetSetting("FromAddress");

            if (string.IsNullOrEmpty(smtpServer) || string.IsNullOrEmpty(smtpPortStr) ||
                string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(fromAddress))
            {
                return false;
            }

            if (!int.TryParse(smtpPortStr, out var smtpPort))
            {
                return false;
            }

            using var client = new SmtpClient(smtpServer, smtpPort)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            var message = new MailMessage(fromAddress, recipient)
            {
                Subject = "Encrypted Message QR Code from PoorMansHSM",
                Body = """
                    You have received an encrypted message.
                    
                    Scan the attached QR code with your PoorMansHSM app to decrypt the message.
                    
                    ---
                    This message was sent using PoorMansHSM Test Application.
                    """
            };

            // Attach QR code image
            using var ms = new MemoryStream(qrCodeImage);
            var attachment = new Attachment(ms, "encrypted_message_qr.png", "image/png");
            message.Attachments.Add(attachment);

            await client.SendMailAsync(message);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
