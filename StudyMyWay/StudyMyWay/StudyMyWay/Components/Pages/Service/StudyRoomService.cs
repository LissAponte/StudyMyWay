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
        private readonly DeckService _decks;
        private readonly CurrentUser _user;

        public StudyRoomService(IMongoDatabase database, ProgressTrackerService trackers, NoteService notes,
                                TimerService timers, RoomFileService files, DeckService decks, CurrentUser user)
        {
            _user = user;
            _rooms = database.GetCollection<StudyRoom>("StudyRooms");
            _trackers = trackers;
            _notes = notes;
            _timers = timers;
            _files = files;
            _decks = decks;
        }

        public async Task<List<StudyRoom>> GetAllAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var rooms = await _rooms.Find(r => r.OwnerId == me).ToListAsync();
            return rooms.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<StudyRoom?> GetAsync(string? id)
        {
            // A typed-in URL might not be a valid id; treat it as "not found".
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _))
                return null;

            var me = await _user.GetIdAsync();
            if (me is null) return null;
            return await _rooms.Find(r => r.Id == id && r.OwnerId == me).FirstOrDefaultAsync();
        }

        public async Task<StudyRoom> CreateAsync(string name, string? description, string color)
        {
            var room = new StudyRoom
            {
                OwnerId = await _user.RequireIdAsync(),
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
        // Flashcard decks are kept; they're just taken out of the room.
        public async Task DeleteAsync(string id, bool deleteNotes)
        {
            // Only the signed-in user's own room, and only what's in it.
            var room = await GetAsync(id);
            if (room is null) return;

            await _trackers.DeleteForRoomAsync(id);
            await _files.DeleteForRoomAsync(id);
            await _timers.DeleteForRoomAsync(id);
            await _decks.DetachRoomAsync(id);
            if (deleteNotes)
                await _notes.DeleteForRoomAsync(id);
            else
                await _notes.UnassignRoomAsync(id);
            await _rooms.DeleteOneAsync(r => r.Id == id && r.OwnerId == room.OwnerId);
        }
    }

    public record RoomContents(int Trackers, int Files, int Timers, int Notes)
    {
        public bool IsEmpty => Trackers + Files + Timers + Notes == 0;
    }
}
