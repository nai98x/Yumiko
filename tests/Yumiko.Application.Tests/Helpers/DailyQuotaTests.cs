using Yumiko.Application.Helpers;

namespace Yumiko.Application.Tests.Helpers;

public class DailyQuotaTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TryTake_StopsAtTheLimit()
    {
        DailyQuota quota = new(2);

        Assert.True(quota.TryTake(Noon));
        Assert.True(quota.TryTake(Noon.AddHours(1)));
        Assert.False(quota.TryTake(Noon.AddHours(2)));
    }

    [Fact]
    public void TryTake_StartsOverOnTheNextUtcDay()
    {
        DailyQuota quota = new(1);

        Assert.True(quota.TryTake(Noon));
        Assert.False(quota.TryTake(Noon.AddHours(11)));
        Assert.True(quota.TryTake(Noon.AddHours(12)));
    }

    [Fact]
    public void TryTake_NeverAllowsWithALimitOfZero() =>
        Assert.False(new DailyQuota(0).TryTake(Noon));

    [Fact]
    public void TryTake_DoesNotExceedTheLimitFromSeveralThreads()
    {
        DailyQuota quota = new(50);
        int taken = 0;

        Parallel.For(0, 1000, _ =>
        {
            if (quota.TryTake(Noon))
            {
                Interlocked.Increment(ref taken);
            }
        });

        Assert.Equal(50, taken);
    }
}
