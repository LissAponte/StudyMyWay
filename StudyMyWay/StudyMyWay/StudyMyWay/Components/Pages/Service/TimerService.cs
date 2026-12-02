using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class TimerService
    {
        private readonly IMongoCollection<StudyTimer> _timers;

        public TimerService(IMongoDatabase database)
        {
            _timers = database.GetCollection<StudyTimer>("Timers");
        }

        // Timers that ran out while nobody was looking are marked finished here.
        public async Task<List<StudyTimer>> GetAllAsync()
        {
            var timers = await _timers.Find(_ => true).ToListAsync();
            var now = DateTime.UtcNow;
            foreach (var timer in timers.Where(t => t.HasRunOut(now)))
                await TryFinishAsync(timer, now);
            return timers.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Running and paused timers, for the floating timer panel. Doesn't finish anything itself.
        public async Task<List<StudyTimer>> GetActiveAsync()
        {
            var timers = await _timers.Find(t => t.EndsAt != null || t.PausedRemainingSeconds != null).ToListAsync();
            return timers.OrderBy(t => t.EndsAt ?? DateTime.MaxValue).ThenBy(t => t.Title).ToList();
        }

        public async Task<List<StudyTimer>> GetForRoomAsync(string roomId)
        {
            var timers = await _timers.Find(t => t.StudyRoomId == roomId).ToListAsync();
            return timers.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<int> DeleteForRoomAsync(string roomId) =>
            (int)(await _timers.DeleteManyAsync(t => t.StudyRoomId == roomId)).DeletedCount;

        // "Delete all timers" on the Timers page.
        public async Task<int> DeleteAllAsync() =>
            (int)(await _timers.DeleteManyAsync(_ => true)).DeletedCount;

        public Task CreateAsync(StudyTimer timer) => _timers.InsertOneAsync(timer);

        public Task SaveAsync(StudyTimer timer) =>
            _timers.ReplaceOneAsync(t => t.Id == timer.Id, timer);

        public Task DeleteAsync(string id) => _timers.DeleteOneAsync(t => t.Id == id);

        // Marks a run-out timer as finished. The floating panel and the Timers page can both
        // notice the same timer hitting zero; only the first one to save counts it, and only
        // that one gets true back (so the "time's up" alert plays once).
        public async Task<bool> TryFinishAsync(StudyTimer timer, DateTime nowUtc)
        {
            if (!timer.HasRunOut(nowUtc)) return false;

            var endsAt = timer.EndsAt;
            timer.Finish(nowUtc);
            var result = await _timers.ReplaceOneAsync(t => t.Id == timer.Id && t.EndsAt == endsAt, timer);
            return result.MatchedCount > 0;
        }
    }
}
