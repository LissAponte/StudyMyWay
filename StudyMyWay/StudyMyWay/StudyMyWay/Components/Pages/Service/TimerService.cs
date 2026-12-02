using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class TimerService
    {
        private readonly IMongoCollection<StudyTimer> _timers;
        private readonly CurrentUser _user;

        public TimerService(IMongoDatabase database, CurrentUser user)
        {
            _timers = database.GetCollection<StudyTimer>("Timers");
            _user = user;
        }

        // Timers that ran out while nobody was looking are marked finished here.
        public async Task<List<StudyTimer>> GetAllAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var timers = await _timers.Find(t => t.OwnerId == me).ToListAsync();
            var now = DateTime.UtcNow;
            foreach (var timer in timers.Where(t => t.HasRunOut(now)))
                await TryFinishAsync(timer, now);
            return timers.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Running and paused timers, for the floating timer panel. Doesn't finish anything itself.
        public async Task<List<StudyTimer>> GetActiveAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();   // e.g. on the login page
            var timers = await _timers.Find(t => t.OwnerId == me && (t.EndsAt != null || t.PausedRemainingSeconds != null)).ToListAsync();
            return timers.OrderBy(t => t.EndsAt ?? DateTime.MaxValue).ThenBy(t => t.Title).ToList();
        }

        public async Task<List<StudyTimer>> GetForRoomAsync(string roomId)
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var timers = await _timers.Find(t => t.OwnerId == me && t.StudyRoomId == roomId).ToListAsync();
            return timers.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<int> DeleteForRoomAsync(string roomId)
        {
            var me = await _user.RequireIdAsync();
            return (int)(await _timers.DeleteManyAsync(t => t.OwnerId == me && t.StudyRoomId == roomId)).DeletedCount;
        }

        // "Delete all timers" on the Timers page.
        public async Task<int> DeleteAllAsync()
        {
            var me = await _user.RequireIdAsync();
            return (int)(await _timers.DeleteManyAsync(t => t.OwnerId == me)).DeletedCount;
        }

        public async Task CreateAsync(StudyTimer timer)
        {
            timer.OwnerId = await _user.RequireIdAsync();
            await _timers.InsertOneAsync(timer);
        }

        public async Task SaveAsync(StudyTimer timer)
        {
            var me = await _user.RequireIdAsync();
            timer.OwnerId = me;
            await _timers.ReplaceOneAsync(t => t.Id == timer.Id && t.OwnerId == me, timer);
        }

        public async Task DeleteAsync(string id)
        {
            var me = await _user.RequireIdAsync();
            await _timers.DeleteOneAsync(t => t.Id == id && t.OwnerId == me);
        }

        // Marks a run-out timer as finished. The floating panel and the Timers page can both
        // notice the same timer hitting zero; only the first one to save counts it, and only
        // that one gets true back (so the "time's up" alert plays once).
        public async Task<bool> TryFinishAsync(StudyTimer timer, DateTime nowUtc)
        {
            if (!timer.HasRunOut(nowUtc)) return false;

            var endsAt = timer.EndsAt;
            timer.Finish(nowUtc);
            var owner = timer.OwnerId;
            var result = await _timers.ReplaceOneAsync(t => t.Id == timer.Id && t.OwnerId == owner && t.EndsAt == endsAt, timer);
            return result.MatchedCount > 0;
        }
    }
}
