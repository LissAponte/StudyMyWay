using MongoDB.Bson;
using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class StudyRoomService
    {
        private readonly IMongoCollection<StudyRoom> _rooms;
        private readonly ProgressTrackerService _trackers;
        private readonly NoteService _notes;
        private readonly TimerService _timers;
        private readonly RoomFileService _files;

        public StudyRoomService(IMongoDatabase database, ProgressTrackerService trackers, NoteService notes,
                                TimerService timers, RoomFileService files)
        {
            _rooms = database.GetCollection<StudyRoom>("StudyRooms");
            _trackers = trackers;
            _notes = notes;
            _timers = timers;
            _files = files;
        }

        public async Task<List<StudyRoom>> GetAllAsync()
        {
            var rooms = await _rooms.Find(_ => true).ToListAsync();
            return rooms.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<StudyRoom?> GetAsync(string? id)
        {
            // A typed-in URL might not be a valid id; treat it as "not found".
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _))
                return null;

            return await _rooms.Find(r => r.Id == id).FirstOrDefaultAsync();
        }

        public async Task<StudyRoom> CreateAsync(string name, string? description, string color)
        {
            var room = new StudyRoom
            {
                Name = name.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                Color = StudyRoomColors.Safe(color),
            };
            await _rooms.InsertOneAsync(room);
            return room;
        }

        // What's in a room, for the delete warning.
        public async Task<RoomContents> GetContentsAsync(string id) => new(
            Trackers: (await _trackers.GetForRoomAsync(id)).Count,
            Files: (await _files.GetForRoomAsync(id)).Count,
            Timers: (await _timers.GetForRoomAsync(id)).Count,
            Notes: (await _notes.GetForRoomAsync(id)).Count);

        // What's in all rooms together, for the "Delete all study rooms" warning.
        public async Task<RoomContents> GetAllContentsAsync()
        {
            var total = new RoomContents(0, 0, 0, 0);
            foreach (var room in await GetAllAsync())
            {
                var c = await GetContentsAsync(room.Id);
                total = new RoomContents(total.Trackers + c.Trackers, total.Files + c.Files,
                                         total.Timers + c.Timers, total.Notes + c.Notes);
            }
            return total;
        }

        // Deletes every room, each exactly like DeleteAsync below.
        public async Task<int> DeleteAllAsync(bool deleteNotes)
        {
            var rooms = await GetAllAsync();
            foreach (var room in rooms)
                await DeleteAsync(room.Id, deleteNotes);
            return rooms.Count;
        }

        // Deletes the room with its trackers, files and timers.
        // Its notes are deleted too, or kept as "No room" notes if deleteNotes is false.
        public async Task DeleteAsync(string id, bool deleteNotes)
        {
            await _trackers.DeleteForRoomAsync(id);
            await _files.DeleteForRoomAsync(id);
            await _timers.DeleteForRoomAsync(id);
            if (deleteNotes)
                await _notes.DeleteForRoomAsync(id);
            else
                await _notes.UnassignRoomAsync(id);
            await _rooms.DeleteOneAsync(r => r.Id == id);
        }
    }

    public record RoomContents(int Trackers, int Files, int Timers, int Notes)
    {
        public bool IsEmpty => Trackers + Files + Timers + Notes == 0;
    }
}
