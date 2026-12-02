using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // One study room = one course or project (e.g. "Math 101", "Capstone").
    // Stored in the "StudyRooms" collection in MongoDB.
    [BsonIgnoreExtraElements]
    public class StudyRoom
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        // Same field name the StudyRooms collection already uses, so older rooms still load.
        [BsonElement("Study_Room_Name")]
        public string Name { get; set; } = "";

        public string? Description { get; set; }

        public string Color { get; set; } = StudyRoomColors.Default;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // The colors a user can pick for a room. Picked to stay readable with white text.
    public static class StudyRoomColors
    {
        public const string Default = "#9b666b";

        public static readonly IReadOnlyList<(string Hex, string Name)> All = new[]
        {
            ("#9b666b", "Rose"),
            ("#70494a", "Cocoa"),
            ("#6d597a", "Plum"),
            ("#355070", "Navy"),
            ("#3a6b5c", "Forest"),
            ("#9a5b1e", "Amber"),
        };

        // Only ever put a known color into the page's style attribute.
        public static string Safe(string? hex) =>
            All.Any(c => c.Hex == hex) ? hex! : Default;
    }
}
