using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Infrastructure.Tests;

internal sealed class FakeSettings : IAppSettings
{
    public ParanoiaLevel ParanoiaLevel { get; set; }
    public MessageRetention MessageRetention { get; set; }
}

internal sealed class FakeTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
