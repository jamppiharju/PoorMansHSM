using TestApplicationForHSM.Interfaces;

namespace TestApplicationForHSM.Services.MessageDelivery;

/// <summary>
/// Base class for message delivery services with common functionality
/// </summary>
public abstract class BaseMessageDeliveryService : IMessageDeliveryService
{
    protected Dictionary<string, string> Settings { get; } = new();

    public abstract string ServiceName { get; }
    public abstract string ServiceIcon { get; }

    public virtual Task<bool> IsAvailableAsync()
    {
        // Check if all required settings are configured
        var requirements = GetConfigurationRequirements();
        foreach (var requirement in requirements)
        {
            if (!Settings.ContainsKey(requirement) || string.IsNullOrWhiteSpace(Settings[requirement]))
            {
                return Task.FromResult(false);
            }
        }
        return Task.FromResult(true);
    }

    public abstract Task<bool> SendMessageAsync(string recipient, string encryptedMessage);
    
    public abstract Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage);

    public abstract IEnumerable<string> GetConfigurationRequirements();

    public virtual Task<bool> ConfigureAsync(Dictionary<string, string> settings)
    {
        Settings.Clear();
        foreach (var setting in settings)
        {
            Settings[setting.Key] = setting.Value;
        }
        return Task.FromResult(true);
    }

    protected string? GetSetting(string key)
    {
        return Settings.TryGetValue(key, out var value) ? value : null;
    }
}
