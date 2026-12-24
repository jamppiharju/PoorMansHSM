namespace PoorMansHSM.Domain.Interfaces;

[Flags]
public enum ConnectionRisk
{
    None = 0,

    /// <summary>A network that offers internet is connected</summary>
    Network = 1,

    /// <summary>Wi-Fi is switched on, connected or not</summary>
    Wifi = 2,

    /// <summary>There is a SIM card or an active eSIM in the phone</summary>
    Sim = 4
}

/// <summary>
/// Keeps keys and messages unused while the phone is, or easily could be, connected
/// </summary>
public interface INetworkGuard
{
    ConnectionRisk Risk { get; }

    /// <summary>
    /// Raised on any thread when <see cref="Risk"/> changes
    /// </summary>
    event EventHandler? Changed;

    /// <exception cref="DeviceOnlineException">The phone is not safely offline</exception>
    void EnsureOffline()
    {
        if (Risk != ConnectionRisk.None)
            throw new DeviceOnlineException();
    }
}

public class DeviceOnlineException() : InvalidOperationException("The phone is not offline. Turn off its connections to use your keys.");
