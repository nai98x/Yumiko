namespace Yumiko.Application.Helpers;

/// <summary>Thread-safe counter of uses per UTC day. It lives in memory: a restart sets it back to zero.</summary>
public sealed class DailyQuota(int limit)
{
    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _used;

    /// <returns><c>false</c> if the uses of the day are already spent.</returns>
    public bool TryTake(DateTimeOffset now)
    {
        DateOnly day = DateOnly.FromDateTime(now.UtcDateTime);

        lock (_lock)
        {
            if (day != _day)
            {
                _day = day;
                _used = 0;
            }

            if (_used >= limit)
            {
                return false;
            }

            _used++;
            return true;
        }
    }
}
