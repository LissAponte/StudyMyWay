using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // A file (PDF, Word or text) uploaded to a study room.
    // The details live in the "RoomFiles" collection; the file's bytes live in
    // MongoDB GridFS (the "roomfiles.files" / "roomfiles.chunks" collections).
    [BsonIgnoreExtraElements]
    public class RoomFile
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string StudyRoomId { get; set; } = "";

        // Display name the user can edit, e.g. "Week 3 slides".
        public string Title { get; set; } = "";

        // Name of the file as it was uploaded, e.g. "lecture3.pdf".
        public string OriginalFileName { get; set; } = "";

        // ".pdf", ".docx", ".doc" or ".txt"
        public string Extension { get; set; } = "";

        public long SizeBytes { get; set; }

        // Id of the file's bytes in GridFS.
        [BsonRepresentation(BsonType.ObjectId)]
        public string GridFsId { get; set; } = "";

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonIgnore] public string ContentType => Types.TryGetValue(Extension, out var t) ? t.ContentType : "application/octet-stream";
        [BsonIgnore] public string TypeLabel => Types.TryGetValue(Extension, out var t) ? t.Label : "File";
        [BsonIgnore] public bool OpensInBrowser => Types.TryGetValue(Extension, out var t) && t.OpensInBrowser;

        // Name used when downloading: the title plus the right extension.
        [BsonIgnore]
        public string DownloadName =>
            Title.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? Title : Title + Extension;

        // The only kinds of file a room accepts.
        public static readonly IReadOnlyDictionary<string, (string ContentType, string Label, bool OpensInBrowser)> Types =
            new Dictionary<string, (string, string, bool)>(StringComparer.OrdinalIgnoreCase)
            {
                [".pdf"] = ("application/pdf", "PDF", true),
                [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "Word", false),
                [".doc"] = ("application/msword", "Word", false),
                [".txt"] = ("text/plain; charset=utf-8", "Text", true),
            };

        public const long MaxSizeBytes = 25 * 1024 * 1024; // 25 MB

        // For the <InputFile accept="..."> attribute.
        public static string AcceptAttribute => string.Join(",", Types.Keys);

        public static string FormatSize(long bytes) =>
            bytes >= 1024 * 1024 ? $"{bytes / (1024.0 * 1024):0.#} MB"
            : bytes >= 1024 ? $"{bytes / 1024.0:0} KB"
            : $"{bytes} bytes";
    }
}
