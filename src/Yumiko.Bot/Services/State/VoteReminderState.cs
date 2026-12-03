using System.Collections.Concurrent;

namespace Yumiko.Bot.Services.State;

public sealed class VoteReminderState
{
    private readonly ConcurrentDictionary<ulong, DateTimeOffset> _lastChecks = new();

    public bool TryClaim(ulong userId, TimeSpan cooldown)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        while (true)
        {
            if (!_lastChecks.TryGetValue(userId, out DateTimeOffset last))
            {
                if (_lastChecks.TryAdd(userId, now))
                {
                    PruneExpired(now, cooldown);
                    return true;
                }

                continue;
            }

            if (now - last < cooldown)
            {
                return false;
            }

            if (_lastChecks.TryUpdate(userId, now, last))
            {
                return true;
            }
        }
    }

    private void PruneExpired(DateTimeOffset now, TimeSpan cooldown)
    {
        foreach ((ulong userId, DateTimeOffset last) in _lastChecks)
        {
            if (now - last >= cooldown)
            {
                _lastChecks.TryRemove(new KeyValuePair<ulong, DateTimeOffset>(userId, last));
            }
        }
    }
}
