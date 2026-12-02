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

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        public string Title { get; set; } = "";

        public string Content { get; set; } = "";

        // The study room this note belongs to (null = not in a room).
        [BsonRepresentation(BsonType.ObjectId)]
        public string? StudyRoomId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonIgnore]
        public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "Untitled note" : Title;

        // Why a note can't be saved, or null if it's fine.
        // Both the title and the note itself are required, and each has a length limit.
        public static string? Check(string? title, string? content)
        {
            if (string.IsNullOrWhiteSpace(title))
                return "Give the note a title.";
            if (string.IsNullOrWhiteSpace(content))
                return "Write something in the note before saving.";
            if (title.Trim().Length > Limits.TextBox)
                return $"Keep the title to {Limits.TextBox} characters or fewer.";
            if (content.Length > Limits.NoteContent)
                return $"Keep the note to {Limits.NoteContent} characters or fewer.";
            return null;
        }

        // First part of the note for previews on cards.
        public string Preview(int maxLength = 180)
        {
            var text = Content.Trim();
            return text.Length <= maxLength ? text : text[..maxLength].TrimEnd() + "…";
        }
    }
}
