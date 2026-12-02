using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // A note, optionally filed under a study room.
    // Stored in the "Notes" collection in MongoDB.
    // (Named StudyNote because the Notes/Note.razor page already compiles to a class called "Note".)
    [BsonIgnoreExtraElements]
    public class StudyNote
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        public string Title { get; set; } = "";

        public string Content { get; set; } = "";

        // The study room this note belongs to (null = not in a room).
        [BsonRepresentation(BsonType.ObjectId)]
        public string? StudyRoomId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonIgnore]
        public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "Untitled note" : Title;

        // First part of the note for previews on cards.
        public string Preview(int maxLength = 180)
        {
            var text = Content.Trim();
            return text.Length <= maxLength ? text : text[..maxLength].TrimEnd() + "…";
        }
    }
}
