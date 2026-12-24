using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Infrastructure.Tests;

internal sealed class FakeNetworkGuard : INetworkGuard
{
    public bool IsOnline { get; set; }

    public ConnectionRisk Risk => IsOnline ? ConnectionRisk.Network : ConnectionRisk.None;

    public event EventHandler? Changed { add { } remove { } }
}
