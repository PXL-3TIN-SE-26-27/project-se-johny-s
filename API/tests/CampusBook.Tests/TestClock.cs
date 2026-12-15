using Microsoft.Extensions.Time.Testing;

namespace CampusBook.Tests;

internal static class TestClock
{
    /// <summary>Default "now" for tests: well before the 2030 reservations the tests use.</summary>
    public static readonly DateTime DefaultNow = new(2029, 12, 1, 9, 0, 0);

    /// <summary>A clock frozen at the given local time (the fake clock's local time zone is UTC).</summary>
    public static FakeTimeProvider At(DateTime localNow)
    {
        return new FakeTimeProvider(new DateTimeOffset(localNow, TimeSpan.Zero));
    }
}
