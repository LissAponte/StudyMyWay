using MongoDB.Bson;
using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class NoteService
    {
        private readonly IMongoCollection<StudyNote> _notes;

        public NoteService(IMongoDatabase database)
        {
            _notes = database.GetCollection<StudyNote>("Notes");
        }

        // Most recently edited first.
        public async Task<List<StudyNote>> GetAllAsync()
        {
            var notes = await _notes.Find(_ => true).ToListAsync();
            return notes.OrderByDescending(n => n.UpdatedAt).ToList();
        }

        public async Task<List<StudyNote>> GetForRoomAsync(string roomId)
        {
            var notes = await _notes.Find(n => n.StudyRoomId == roomId).ToListAsync();
            return notes.OrderByDescending(n => n.UpdatedAt).ToList();
        }

        public async Task<StudyNote?> GetAsync(string? id)
        {
            // A typed-in URL might not be a valid id; treat it as "not found".
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _))
                return null;

            return await _notes.Find(n => n.Id == id).FirstOrDefaultAsync();
        }

        // Create and Save check the note (title and text required, length limits) and that its
        // room has space. They throw LimitException with a message for the user when it isn't allowed.
        public async Task CreateAsync(StudyNote note)
        {
            await CheckAsync(note);
            note.CreatedAt = note.UpdatedAt = DateTime.UtcNow;
            await _notes.InsertOneAsync(note);
        }

        public async Task SaveAsync(StudyNote note)
        {
            await CheckAsync(note);
            note.UpdatedAt = DateTime.UtcNow;
            await _notes.ReplaceOneAsync(n => n.Id == note.Id, note);
        }

        // How many notes are in each room (for "room is full" warnings).
        public async Task<Dictionary<string, int>> CountByRoomAsync()
        {
            var notes = await _notes.Find(n => n.StudyRoomId != null).ToListAsync();
            return notes.GroupBy(n => n.StudyRoomId!).ToDictionary(g => g.Key, g => g.Count());
        }

        // A study room holds at most 50 notes.
        public static string? CheckRoomHasSpace(int otherNotesInRoom) =>
            otherNotesInRoom >= Limits.NotesPerRoom
                ? $"This study room already has {Limits.NotesPerRoom} notes, the most a room can hold. Delete one first or pick another room."
                : null;

        private async Task CheckAsync(StudyNote note)
        {
            var problem = StudyNote.Check(note.Title, note.Content);
            if (problem is null && note.StudyRoomId is { } roomId)
            {
                // Don't count the note itself when it's already in this room.
                var others = await _notes.CountDocumentsAsync(n => n.StudyRoomId == roomId && n.Id != note.Id);
                problem = CheckRoomHasSpace((int)others);
            }
            if (problem is not null) throw new LimitException(problem);
        }

        public Task DeleteAsync(string id) => _notes.DeleteOneAsync(n => n.Id == id);

        // "Delete all notes" on the Notes page.
        public async Task<int> DeleteAllAsync() =>
            (int)(await _notes.DeleteManyAsync(_ => true)).DeletedCount;

        // Used when a study room is deleted and the user chose to delete its notes.
        public async Task<int> DeleteForRoomAsync(string roomId) =>
            (int)(await _notes.DeleteManyAsync(n => n.StudyRoomId == roomId)).DeletedCount;

        // Used when a study room is deleted and the user chose to keep its notes ("No room").
        public async Task UnassignRoomAsync(string roomId)
        {
            foreach (var note in await GetForRoomAsync(roomId))
            {
                note.StudyRoomId = null;
                await _notes.ReplaceOneAsync(n => n.Id == note.Id, note);
            }
        }
    }
}
