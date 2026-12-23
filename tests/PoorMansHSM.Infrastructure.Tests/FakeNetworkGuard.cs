using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Infrastructure.Tests;

internal sealed class FakeNetworkGuard : INetworkGuard
{
    public bool IsOnline { get; set; }

    public event EventHandler? Changed { add { } remove { } }
}
