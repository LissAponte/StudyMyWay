using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class ProgressTrackerService
    {
        private readonly IMongoCollection<AssignmentTracker> _trackers;

        public ProgressTrackerService(IMongoDatabase database)
        {
            _trackers = database.GetCollection<AssignmentTracker>("ProgressTrackers");
        }

        public async Task<List<AssignmentTracker>> GetAllAsync()
        {
            var trackers = await _trackers.Find(_ => true).ToListAsync();
            return Sort(trackers);
        }

        public async Task<List<AssignmentTracker>> GetForRoomAsync(string roomId)
        {
            var trackers = await _trackers.Find(t => t.StudyRoomId == roomId).ToListAsync();
            return Sort(trackers);
        }

        public Task CreateAsync(AssignmentTracker tracker) => _trackers.InsertOneAsync(tracker);

        public Task SaveAsync(AssignmentTracker tracker) =>
            _trackers.ReplaceOneAsync(t => t.Id == tracker.Id, tracker);

        public Task DeleteAsync(string id) => _trackers.DeleteOneAsync(t => t.Id == id);

        // "Delete all trackers" on the Progress Tracker page.
        public async Task<int> DeleteAllAsync() =>
            (int)(await _trackers.DeleteManyAsync(_ => true)).DeletedCount;

        // Used when a study room is deleted.
        public async Task<int> DeleteForRoomAsync(string roomId) =>
            (int)(await _trackers.DeleteManyAsync(t => t.StudyRoomId == roomId)).DeletedCount;

        // Unfinished work first, then soonest due date, then newest.
        public static List<AssignmentTracker> Sort(IEnumerable<AssignmentTracker> trackers) =>
            trackers
                .OrderBy(t => t.IsComplete)
                .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
                .ThenByDescending(t => t.CreatedAt)
                .ToList();
    }
}
