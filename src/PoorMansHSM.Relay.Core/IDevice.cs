namespace PoorMansHSM.Relay;

/// <summary>
/// What the screens need from the phone or computer they run on
/// </summary>
public interface IDevice
{
    /// <summary>
    /// The app is visible again after being in the background, where the connection may have been lost
    /// </summary>
    event Action? Resumed;

    /// <summary>
    /// Folder that only this app uses
    /// </summary>
    string DataDirectory { get; }

    /// <summary>
    /// Lets the user scan a QR code. Returns null if they cancel.
    /// </summary>
    /// <exception cref="RelayException">The camera can't be used</exception>
    Task<string?> ScanQrCodeAsync();

    Task<string?> GetClipboardTextAsync();
}

/// <summary>
/// Small values protected by the operating system
/// </summary>
public interface ISecretStore
{
    Task<string?> GetAsync(string name);

    Task SetAsync(string name, string value);

    void Remove(string name);
}

/// <summary>
/// A problem with a message that can be shown to the user as it is
/// </summary>
public class RelayException(string message, Exception? innerException = null) : Exception(message, innerException);
