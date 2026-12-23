using Android.Content;
using Android.Net;
using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui.Platforms.Android.Services;

/// <summary>
/// Follows every network that offers internet, such as Wi-Fi, mobile data and shared connections,
/// also when Android has not confirmed that the internet can be reached
/// </summary>
public sealed class AndroidNetworkGuard : ConnectivityManager.NetworkCallback, INetworkGuard
{
    private readonly object _lock = new();
    private readonly HashSet<long> _networkHandles = new();

    public AndroidNetworkGuard()
    {
        var connectivity = (ConnectivityManager)Platform.AppContext.GetSystemService(Context.ConnectivityService)!;
        var request = new NetworkRequest.Builder().AddCapability(NetCapability.Internet)!.Build()!;

        lock (_lock)
        {
            connectivity.RegisterNetworkCallback(request, this);

            // The callback reports existing networks too, but only after the app has started
#pragma warning disable CA1422 // Nothing else lists the networks synchronously
            foreach (var network in connectivity.GetAllNetworks())
#pragma warning restore CA1422
            {
                if (connectivity.GetNetworkCapabilities(network)?.HasCapability(NetCapability.Internet) == true)
                    _networkHandles.Add(network.NetworkHandle);
            }
        }
    }

    public event EventHandler? Changed;

    public bool IsOnline
    {
        get
        {
            lock (_lock)
                return _networkHandles.Count > 0;
        }
    }

    public override void OnAvailable(Network network) => Update(handles => handles.Add(network.NetworkHandle));

    public override void OnLost(Network network) => Update(handles => handles.Remove(network.NetworkHandle));

    private void Update(Action<HashSet<long>> change)
    {
        bool changed;
        lock (_lock)
        {
            var wasOnline = _networkHandles.Count > 0;
            change(_networkHandles);
            changed = wasOnline != _networkHandles.Count > 0;
        }

        if (changed)
            Changed?.Invoke(this, EventArgs.Empty);
    }
}
