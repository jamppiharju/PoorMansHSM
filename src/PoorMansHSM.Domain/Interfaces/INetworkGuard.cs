namespace PoorMansHSM.Domain.Interfaces;

/// <summary>
/// Keeps keys and messages unused while the phone has a network connection
/// </summary>
public interface INetworkGuard
{
    bool IsOnline { get; }

    /// <summary>
    /// Raised on any thread when <see cref="IsOnline"/> changes
    /// </summary>
    event EventHandler? Changed;

    /// <exception cref="DeviceOnlineException">The phone has a network connection</exception>
    void EnsureOffline()
    {
        if (IsOnline)
            throw new DeviceOnlineException();
    }
}

public class DeviceOnlineException() : InvalidOperationException("The phone is connected to a network. Disconnect it to use your keys.");
