using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // One tracker = one assignment or task. Each tracker keeps its own goal,
    // to-do list and time spent, so progress is tracked per assignment.
    // Stored in the "ProgressTrackers" collection in MongoDB.
    [BsonIgnoreExtraElements]
    public class AssignmentTracker
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        public string Title { get; set; } = "";

        // The study room this assignment belongs to (null = not in a room).
        [BsonRepresentation(BsonType.ObjectId)]
        public string? StudyRoomId { get; set; }

        public string? Goal { get; set; }

        [BsonDateTimeOptions(DateOnly = true)]
        public DateTime? DueDate { get; set; }

        // Used only while the to-do list is empty.
        public int ManualPercent { get; set; }

        public List<TrackerTask> Tasks { get; set; } = new();

        // Time from finished work sessions.
        public long SecondsSpent { get; set; }

        // When the current work session started (UTC). Null when not working.
        public DateTime? WorkingSince { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonIgnore]
        public bool IsWorking => WorkingSince != null;

        // Progress comes from the to-do list when there is one, otherwise from the slider.
        [BsonIgnore]
        public int Percent => Tasks.Count == 0
            ? Math.Clamp(ManualPercent, 0, 100)
            : (int)Math.Round(100.0 * Tasks.Count(t => t.Done) / Tasks.Count);

        [BsonIgnore]
        public bool IsComplete => Percent >= 100;

        public TimeSpan TimeSpent(DateTime nowUtc)
        {
            var total = TimeSpan.FromSeconds(SecondsSpent);
            if (WorkingSince is { } start && nowUtc > start)
                total += nowUtc - start;
            return total;
        }

        // Why a tracker can't be saved, or null if it's fine.
        public static string? Check(string? title, DateTime? dueDate, DateTime today)
        {
            if (string.IsNullOrWhiteSpace(title))
                return SharedResource.Get("Give the tracker a name.");
            if (title.Trim().Length > Limits.TextBox)
                return SharedResource.Get("Keep the name to {0} characters or fewer.", Limits.TextBox);
            return CheckDueDate(dueDate, today);
        }

        // A due date is optional, but must fall within 10 years before or after the current year.
        public static string? CheckDueDate(DateTime? dueDate, DateTime today)
        {
            if (dueDate is not { } due) return null;
            if (due < EarliestDueDate(today) || due > LatestDueDate(today))
                return SharedResource.Get("Pick a due date between {0} and {1}.", EarliestDueDate(today).Year, LatestDueDate(today).Year);
            return null;
        }

        public static DateTime EarliestDueDate(DateTime today) => new(today.Year - Limits.DueDateYears, 1, 1);

        public static DateTime LatestDueDate(DateTime today) => new(today.Year + Limits.DueDateYears, 12, 31);

        // e.g. "45s", "12m 05s", "2h 15m"
        public static string FormatDuration(TimeSpan t) =>
            t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m"
            : t.TotalMinutes >= 1 ? $"{t.Minutes}m {t.Seconds:00}s"
            : $"{t.Seconds}s";

        // A finished assignment doesn't collect more time.
        public void StartWork(DateTime nowUtc)
        {
            if (IsComplete) return;
            WorkingSince ??= nowUtc;
        }

        // Stops the work session once everything is done. Returns true if it stopped one.
        public bool StopIfComplete(DateTime nowUtc)
        {
            if (!IsComplete || !IsWorking) return false;
            StopWork(nowUtc);
            return true;
        }

        public void StopWork(DateTime nowUtc)
        {
            if (WorkingSince is not { } start) return;
            SecondsSpent += (long)Math.Max(0, (nowUtc - start).TotalSeconds);
            WorkingSince = null;
        }
    }

    public class TrackerTask
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = "";
        public bool Done { get; set; }
        public DateTime? DoneAt { get; set; }
    }
}
