using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class ProgressTrackerService
    {
        private readonly IMongoCollection<AssignmentTracker> _trackers;
        private readonly CurrentUser _user;

        public ProgressTrackerService(IMongoDatabase database, CurrentUser user)
        {
            _trackers = database.GetCollection<AssignmentTracker>("ProgressTrackers");
            _user = user;
        }

        public async Task<List<AssignmentTracker>> GetAllAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var trackers = await _trackers.Find(t => t.OwnerId == me).ToListAsync();
            return Sort(trackers);
        }

        public async Task<List<AssignmentTracker>> GetForRoomAsync(string roomId)
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var trackers = await _trackers.Find(t => t.OwnerId == me && t.StudyRoomId == roomId).ToListAsync();
            return Sort(trackers);
        }

        // Checks the name, the due date and that the room has space before saving.
        // Throws LimitException with a message for the user when something isn't allowed.
        public async Task CreateAsync(AssignmentTracker tracker)
        {
            var me = await _user.RequireIdAsync();
            tracker.OwnerId = me;
            var problem = AssignmentTracker.Check(tracker.Title, tracker.DueDate, DateTime.Today);
            if (problem is null && tracker.StudyRoomId is { } roomId)
            {
                var inRoom = await _trackers.CountDocumentsAsync(t => t.OwnerId == me && t.StudyRoomId == roomId);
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

        public async Task SaveAsync(AssignmentTracker tracker)
        {
            var me = await _user.RequireIdAsync();
            tracker.OwnerId = me;
            await _trackers.ReplaceOneAsync(t => t.Id == tracker.Id && t.OwnerId == me, tracker);
        }

        public async Task DeleteAsync(string id)
        {
            var me = await _user.RequireIdAsync();
            await _trackers.DeleteOneAsync(t => t.Id == id && t.OwnerId == me);
        }

        // "Delete all trackers" on the Progress Tracker page.
        public async Task<int> DeleteAllAsync()
        {
            var me = await _user.RequireIdAsync();
            return (int)(await _trackers.DeleteManyAsync(t => t.OwnerId == me)).DeletedCount;
        }

        // Used when a study room is deleted.
        public async Task<int> DeleteForRoomAsync(string roomId)
        {
            var me = await _user.RequireIdAsync();
            return (int)(await _trackers.DeleteManyAsync(t => t.OwnerId == me && t.StudyRoomId == roomId)).DeletedCount;
        }

        // Unfinished work first, then soonest due date, then newest.
        public static List<AssignmentTracker> Sort(IEnumerable<AssignmentTracker> trackers) =>
            trackers
                .OrderBy(t => t.IsComplete)
                .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
                .ThenByDescending(t => t.CreatedAt)
                .ToList();
    }
}
