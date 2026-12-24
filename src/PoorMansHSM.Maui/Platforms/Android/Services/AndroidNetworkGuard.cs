using Android.Content;
using Android.Net;
using Android.Net.Wifi;
using Android.Telephony;
using AndroidX.Core.Content;
using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui.Platforms.Android.Services;

/// <summary>
/// Follows networks that offer internet (also when Android has not confirmed that the internet can be reached),
/// the Wi-Fi switch and SIM cards
/// </summary>
public sealed class AndroidNetworkGuard : ConnectivityManager.NetworkCallback, INetworkGuard
{
    // TelephonyIntents.ACTION_SIM_STATE_CHANGED. The public replacement needs a permission that only system apps get.
    private const string SimStateChanged = "android.intent.action.SIM_STATE_CHANGED";

    private readonly object _lock = new();
    private readonly HashSet<long> _networkHandles = new();
    private readonly WifiManager? _wifi;
    private readonly TelephonyManager? _telephony;
    private readonly Receiver _receiver;
    private ConnectionRisk _lastRisk;

    public AndroidNetworkGuard()
    {
        var context = Platform.AppContext;
        _wifi = context.GetSystemService(Context.WifiService) as WifiManager;
        _telephony = context.GetSystemService(Context.TelephonyService) as TelephonyManager;

        var connectivity = (ConnectivityManager)context.GetSystemService(Context.ConnectivityService)!;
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

            _lastRisk = Risk;
        }

        // Exported, because SIM changes are sent by the phone app. The content is ignored, so a forged one does no harm.
        _receiver = new Receiver(CheckForChange);
        var filter = new IntentFilter(WifiManager.WifiStateChangedAction);
        filter.AddAction(SimStateChanged);
        ContextCompat.RegisterReceiver(context, _receiver, filter, ContextCompat.ReceiverExported);
    }

    public event EventHandler? Changed;

#if TEST_VERSION
    /// <summary>
    /// Makes the app act as if the phone is offline
    /// </summary>
    public bool IsCheckDisabled
    {
        get => Preferences.Default.Get(nameof(IsCheckDisabled), false);
        set
        {
            Preferences.Default.Set(nameof(IsCheckDisabled), value);
            CheckForChange();
        }
    }
#endif

    public ConnectionRisk Risk
    {
        get
        {
#if TEST_VERSION
            if (IsCheckDisabled)
                return ConnectionRisk.None;
#endif
            var risk = ConnectionRisk.None;
            lock (_lock)
            {
                if (_networkHandles.Count > 0)
                    risk |= ConnectionRisk.Network;
            }

            if (_wifi?.WifiState is WifiState.Enabled or WifiState.Enabling)
                risk |= ConnectionRisk.Wifi;
            if (HasSim())
                risk |= ConnectionRisk.Sim;
            return risk;
        }
    }

    public override void OnAvailable(Network network)
    {
        lock (_lock)
            _networkHandles.Add(network.NetworkHandle);
        CheckForChange();
    }

    public override void OnLost(Network network)
    {
        lock (_lock)
            _networkHandles.Remove(network.NetworkHandle);
        CheckForChange();
    }

    /// <summary>
    /// Only states that prove that there is a SIM. Others, such as NotReady, also occur without one.
    /// </summary>
    private bool HasSim()
    {
        if (_telephony == null)
            return false;
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return IsPresent(_telephony.SimState);

#pragma warning disable CA1422 // The replacement needs Android 11
        var slots = _telephony.PhoneCount;
#pragma warning restore CA1422
        for (var slot = 0; slot < slots; slot++)
        {
            if (IsPresent(_telephony.GetSimState(slot)))
                return true;
        }
        return false;

        static bool IsPresent(SimState state) =>
            state is SimState.Ready or SimState.PinRequired or SimState.PukRequired or SimState.NetworkLocked;
    }

    private void CheckForChange()
    {
        lock (_lock)
        {
            var risk = Risk;
            if (risk == _lastRisk)
                return;
            _lastRisk = risk;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private sealed class Receiver(Action onReceive) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent) => onReceive();
    }
}
