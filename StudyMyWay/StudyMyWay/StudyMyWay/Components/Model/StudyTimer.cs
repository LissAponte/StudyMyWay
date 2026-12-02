using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    // A saved, reusable countdown timer such as "Pomodoro – 25 min".
    // Stored in the "Timers" collection in MongoDB. The running state is saved too,
    // so a timer keeps counting if you leave the page and come back.
    [BsonIgnoreExtraElements]
    public class StudyTimer
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        public string Title { get; set; } = "";

        public int DurationSeconds { get; set; } = 25 * 60;

        // The study room this timer belongs to (null = not in a room).
        [BsonRepresentation(BsonType.ObjectId)]
        public string? StudyRoomId { get; set; }

        // When the running countdown reaches zero (UTC). Null when not running.
        public DateTime? EndsAt { get; set; }

        // Seconds left when paused. Null when not paused.
        public int? PausedRemainingSeconds { get; set; }

        public int TimesCompleted { get; set; }

        public DateTime? LastFinishedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonIgnore] public bool IsRunning => EndsAt is not null;
        [BsonIgnore] public bool IsPaused => EndsAt is null && PausedRemainingSeconds is not null;

        public TimeSpan Remaining(DateTime nowUtc)
        {
            if (EndsAt is { } end)
                return end > nowUtc ? end - nowUtc : TimeSpan.Zero;
            if (PausedRemainingSeconds is { } paused)
                return TimeSpan.FromSeconds(paused);
            return TimeSpan.FromSeconds(DurationSeconds);
        }

        // True when a running timer has reached zero and should be marked finished.
        public bool HasRunOut(DateTime nowUtc) => EndsAt is { } end && end <= nowUtc;

        // 0–100: how much of the timer has elapsed.
        public int PercentElapsed(DateTime nowUtc)
        {
            if (DurationSeconds <= 0) return 0;
            var left = Remaining(nowUtc).TotalSeconds;
            return (int)Math.Clamp(Math.Round(100 * (1 - left / DurationSeconds)), 0, 100);
        }

        public void Start(DateTime nowUtc)
        {
            if (IsRunning) return;
            var seconds = PausedRemainingSeconds ?? DurationSeconds;
            var end = nowUtc.AddSeconds(seconds);
            // MongoDB stores times to the millisecond; match that so the saved value compares equal.
            EndsAt = end.AddTicks(-(end.Ticks % TimeSpan.TicksPerMillisecond));
            PausedRemainingSeconds = null;
        }

        public void Pause(DateTime nowUtc)
        {
            if (!IsRunning) return;
            PausedRemainingSeconds = (int)Math.Ceiling(Remaining(nowUtc).TotalSeconds);
            EndsAt = null;
        }

        public void Reset()
        {
            EndsAt = null;
            PausedRemainingSeconds = null;
        }

        public void Finish(DateTime nowUtc)
        {
            LastFinishedAt = EndsAt ?? nowUtc;
            TimesCompleted++;
            Reset();
        }

        // 25:00, 1:05:00
        public static string FormatClock(TimeSpan t)
        {
            var total = (int)Math.Ceiling(t.TotalSeconds);
            var h = total / 3600;
            var m = total % 3600 / 60;
            var s = total % 60;
            return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
        }

        // "25 min", "1 h 30 min"
        public static string FormatLength(int seconds)
        {
            var h = seconds / 3600;
            var m = seconds % 3600 / 60;
            if (h == 0) return $"{m} min";
            return m == 0 ? $"{h} h" : $"{h} h {m} min";
        }
    }
}
