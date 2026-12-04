using Microsoft.Extensions.Caching.Memory;

namespace StudyMyWay.Components.Pages.Service
{
    // Limits for six-digit codes, so they can't be guessed or used to flood someone's inbox:
    // - at most MaxWrongCodes wrong tries per account per purpose in WrongCodeWindow
    // - at most one new code per account per purpose every ResendWait
    // Kept in memory: restarting the app clears the counts, which is fine for these limits.
    public sealed class CodeGuard
    {
        public const int MaxWrongCodes = 5;
        public static readonly TimeSpan WrongCodeWindow = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan ResendWait = TimeSpan.FromSeconds(60);

        private readonly IMemoryCache _cache;
        private readonly object _lock = new();

        public CodeGuard(IMemoryCache cache) => _cache = cache;

        public bool TooManyWrong(string userId, string purpose)
        {
            lock (_lock)
                return _cache.Get<WrongCount>(WrongKey(userId, purpose)) is { } wrong && wrong.Count >= MaxWrongCodes;
        }

        public void RecordWrong(string userId, string purpose)
        {
            lock (_lock)
            {
                var key = WrongKey(userId, purpose);
                // The window starts at the first wrong code and isn't extended by later ones.
                var entry = _cache.Get<WrongCount>(key);
                if (entry is null)
                    _cache.Set(key, new WrongCount(1), WrongCodeWindow);
                else
                    entry.Count++;
            }
        }

        public void Clear(string userId, string purpose) => _cache.Remove(WrongKey(userId, purpose));

        // True if a new code may be sent now (and starts the wait); false if one was sent too recently.
        public bool TryStartSend(string userId, string purpose)
        {
            lock (_lock)
            {
                var key = $"code-sent:{purpose}:{userId}";
                if (_cache.TryGetValue(key, out _)) return false;
                _cache.Set(key, true, ResendWait);
                return true;
            }
        }

        private static string WrongKey(string userId, string purpose) => $"code-wrong:{purpose}:{userId}";

        // A small box so the count can go up without resetting the expiry.
        private sealed class WrongCount(int count)
        {
            public int Count = count;
        }
    }
}
