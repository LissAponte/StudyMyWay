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

        public Task CreateAsync(StudyNote note)
        {
            note.CreatedAt = note.UpdatedAt = DateTime.UtcNow;
            return _notes.InsertOneAsync(note);
        }

        public Task SaveAsync(StudyNote note)
        {
            note.UpdatedAt = DateTime.UtcNow;
            return _notes.ReplaceOneAsync(n => n.Id == note.Id, note);
        }

        public Task DeleteAsync(string id) => _notes.DeleteOneAsync(n => n.Id == id);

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
