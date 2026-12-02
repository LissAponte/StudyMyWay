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

        // Checks the name, the due date and that the room has space before saving.
        // Throws LimitException with a message for the user when something isn't allowed.
        public async Task CreateAsync(AssignmentTracker tracker)
        {
            var problem = AssignmentTracker.Check(tracker.Title, tracker.DueDate, DateTime.Today);
            if (problem is null && tracker.StudyRoomId is { } roomId)
            {
                var inRoom = await _trackers.CountDocumentsAsync(t => t.StudyRoomId == roomId);
                problem = CheckRoomHasSpace((int)inRoom);
            }
            if (problem is not null) throw new LimitException(problem);

            await _trackers.InsertOneAsync(tracker);
        }

        // A study room holds at most 20 trackers.
        public static string? CheckRoomHasSpace(int trackersInRoom) =>
            trackersInRoom >= Limits.TrackersPerRoom
                ? $"This study room already has {Limits.TrackersPerRoom} trackers, the most a room can hold. Delete one first or pick another room."
                : null;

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
