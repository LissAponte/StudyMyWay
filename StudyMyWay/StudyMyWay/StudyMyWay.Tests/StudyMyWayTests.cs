using System.Globalization;
using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
using StudyMyWay.Components.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// Unit tests for StudyMyWay's core logic. None of these need MongoDB running:
// they test the models and the static helpers that the pages and services rely on.
// Times are passed in as fixed dates, so the tests never depend on the real clock.
namespace StudyMyWay.Tests
{
    // ---------- Progress tracker (one assignment) ----------
    [TestClass]
    public class AssignmentTrackerTests
    {
        private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        private static AssignmentTracker WithTasks(params bool[] done)
        {
            var tracker = new AssignmentTracker { Title = "Problem set" };
            foreach (var d in done)
                tracker.Tasks.Add(new TrackerTask { Text = "task", Done = d });
            return tracker;
        }

        [TestMethod]
        [DataRow(0, 0)]
        [DataRow(40, 40)]
        [DataRow(100, 100)]
        [DataRow(150, 100)] // clamped
        [DataRow(-20, 0)]   // clamped
        public void Percent_UsesSlider_WhenThereAreNoTodos(int manual, int expected)
        {
            var tracker = new AssignmentTracker { ManualPercent = manual };
            Assert.AreEqual(expected, tracker.Percent);
        }

        [TestMethod]
        public void Percent_UsesTodoList_InsteadOfSlider()
        {
            var tracker = WithTasks(true, false, false);
            tracker.ManualPercent = 90;
            Assert.AreEqual(33, tracker.Percent);
        }

        [TestMethod]
        public void Percent_RoundsToNearestWholeNumber()
        {
            Assert.AreEqual(67, WithTasks(true, true, false).Percent);
        }

        [TestMethod]
        public void IsComplete_OnlyWhenEveryTodoIsDone()
        {
            Assert.IsFalse(WithTasks(true, false).IsComplete);
            Assert.IsTrue(WithTasks(true, true).IsComplete);
        }

        [TestMethod]
        public void IsComplete_WhenSliderAt100()
        {
            Assert.IsTrue(new AssignmentTracker { ManualPercent = 100 }.IsComplete);
            Assert.IsFalse(new AssignmentTracker { ManualPercent = 99 }.IsComplete);
        }

        [TestMethod]
        public void StartThenStop_AddsTheSessionToTimeSpent()
        {
            var tracker = new AssignmentTracker();
            tracker.StartWork(Start);
            tracker.StopWork(Start.AddSeconds(90));

            Assert.AreEqual(90, tracker.SecondsSpent);
            Assert.IsFalse(tracker.IsWorking);
            Assert.IsNull(tracker.WorkingSince);
        }

        [TestMethod]
        public void Sessions_AddUp()
        {
            var tracker = new AssignmentTracker();
            tracker.StartWork(Start);
            tracker.StopWork(Start.AddMinutes(10));
            tracker.StartWork(Start.AddHours(1));
            tracker.StopWork(Start.AddHours(1).AddMinutes(5));

            Assert.AreEqual(15 * 60, tracker.SecondsSpent);
        }

        [TestMethod]
        public void StartWork_Twice_DoesNotResetTheStartTime()
        {
            var tracker = new AssignmentTracker();
            tracker.StartWork(Start);
            tracker.StartWork(Start.AddMinutes(5));
            Assert.AreEqual(Start, tracker.WorkingSince);
        }

        [TestMethod]
        public void StopWork_WhenNotWorking_DoesNothing()
        {
            var tracker = new AssignmentTracker { SecondsSpent = 30 };
            tracker.StopWork(Start);
            Assert.AreEqual(30, tracker.SecondsSpent);
        }

        [TestMethod]
        public void StopWork_WithAStopTimeBeforeTheStart_NeverSubtracts()
        {
            var tracker = new AssignmentTracker { SecondsSpent = 30 };
            tracker.StartWork(Start);
            tracker.StopWork(Start.AddMinutes(-5));
            Assert.AreEqual(30, tracker.SecondsSpent);
        }

        [TestMethod]
        public void TimeSpent_WhileWorking_IncludesTheRunningSession()
        {
            var tracker = new AssignmentTracker { SecondsSpent = 60 };
            tracker.StartWork(Start);
            Assert.AreEqual(TimeSpan.FromSeconds(60 + 120), tracker.TimeSpent(Start.AddMinutes(2)));
        }

        [TestMethod]
        public void StartWork_OnAFinishedAssignment_DoesNotStart()
        {
            var tracker = WithTasks(true);
            tracker.StartWork(Start);
            Assert.IsFalse(tracker.IsWorking);
        }

        [TestMethod]
        public void StopIfComplete_StopsTheTimer_WhenTheLastTodoIsDone()
        {
            var tracker = WithTasks(false);
            tracker.StartWork(Start);
            tracker.Tasks[0].Done = true;

            Assert.IsTrue(tracker.StopIfComplete(Start.AddMinutes(3)));
            Assert.IsFalse(tracker.IsWorking);
            Assert.AreEqual(180, tracker.SecondsSpent);
        }

        [TestMethod]
        public void StopIfComplete_KeepsCounting_WhileTodosAreLeft()
        {
            var tracker = WithTasks(true, false);
            tracker.StartWork(Start);
            Assert.IsFalse(tracker.StopIfComplete(Start.AddMinutes(3)));
            Assert.IsTrue(tracker.IsWorking);
        }

        [TestMethod]
        [DataRow(0, "0s")]
        [DataRow(45, "45s")]
        [DataRow(12 * 60 + 5, "12m 05s")]
        [DataRow(2 * 3600 + 15 * 60, "2h 15m")]
        [DataRow(26 * 3600, "26h 00m")]
        public void FormatDuration_ReadableText(int seconds, string expected)
        {
            Assert.AreEqual(expected, AssignmentTracker.FormatDuration(TimeSpan.FromSeconds(seconds)));
        }
    }

    // ---------- Tracker list order ----------
    [TestClass]
    public class ProgressTrackerSortTests
    {
        [TestMethod]
        public void Sort_PutsUnfinishedFirst_ThenSoonestDueDate_ThenNewest()
        {
            var day = new DateTime(2026, 12, 1);
            var done = new AssignmentTracker { Title = "done", ManualPercent = 100, DueDate = day };
            var dueLater = new AssignmentTracker { Title = "due later", DueDate = day.AddDays(5) };
            var dueSoon = new AssignmentTracker { Title = "due soon", DueDate = day.AddDays(1) };
            var noDateOld = new AssignmentTracker { Title = "no date old", CreatedAt = day.AddDays(-3) };
            var noDateNew = new AssignmentTracker { Title = "no date new", CreatedAt = day.AddDays(-1) };

            var sorted = ProgressTrackerService.Sort(new[] { done, noDateOld, dueLater, noDateNew, dueSoon });

            CollectionAssert.AreEqual(
                new[] { "due soon", "due later", "no date new", "no date old", "done" },
                sorted.Select(t => t.Title).ToArray());
        }
    }

    // ---------- Saved timers ----------
    [TestClass]
    public class StudyTimerTests
    {
        private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        private static StudyTimer Minutes(int minutes) => new() { Title = "Focus", DurationSeconds = minutes * 60 };

        [TestMethod]
        public void NewTimer_IsReady_WithFullLengthLeft()
        {
            var timer = Minutes(25);
            Assert.IsFalse(timer.IsRunning);
            Assert.IsFalse(timer.IsPaused);
            Assert.AreEqual(TimeSpan.FromMinutes(25), timer.Remaining(Now));
        }

        [TestMethod]
        public void Start_CountsDown()
        {
            var timer = Minutes(25);
            timer.Start(Now);
            Assert.IsTrue(timer.IsRunning);
            Assert.AreEqual(TimeSpan.FromMinutes(24), timer.Remaining(Now.AddMinutes(1)));
        }

        [TestMethod]
        public void Start_SavesEndTimeToTheMillisecond_LikeMongoDb()
        {
            var timer = Minutes(1);
            timer.Start(Now.AddTicks(12_345)); // 1.2345 ms past the second
            Assert.AreEqual(0, timer.EndsAt!.Value.Ticks % TimeSpan.TicksPerMillisecond);
        }

        [TestMethod]
        public void Start_WhileRunning_DoesNothing()
        {
            var timer = Minutes(25);
            timer.Start(Now);
            var end = timer.EndsAt;
            timer.Start(Now.AddMinutes(3));
            Assert.AreEqual(end, timer.EndsAt);
        }

        [TestMethod]
        public void Pause_KeepsTheTimeLeft_AndResumeContinuesFromThere()
        {
            var timer = Minutes(25);
            timer.Start(Now);
            timer.Pause(Now.AddMinutes(10));

            Assert.IsTrue(timer.IsPaused);
            Assert.AreEqual(15 * 60, timer.PausedRemainingSeconds);
            // While paused, waiting doesn't use up time.
            Assert.AreEqual(TimeSpan.FromMinutes(15), timer.Remaining(Now.AddHours(2)));

            timer.Start(Now.AddHours(2));
            Assert.AreEqual(TimeSpan.FromMinutes(14), timer.Remaining(Now.AddHours(2).AddMinutes(1)));
        }

        [TestMethod]
        public void Pause_RoundsPartSecondsUp()
        {
            var timer = Minutes(1);
            timer.Start(Now);
            timer.Pause(Now.AddMilliseconds(500));
            Assert.AreEqual(60, timer.PausedRemainingSeconds);
        }

        [TestMethod]
        public void Reset_GoesBackToTheFullLength()
        {
            var timer = Minutes(25);
            timer.Start(Now);
            timer.Pause(Now.AddMinutes(5));
            timer.Reset();

            Assert.IsFalse(timer.IsRunning);
            Assert.IsFalse(timer.IsPaused);
            Assert.AreEqual(TimeSpan.FromMinutes(25), timer.Remaining(Now));
        }

        [TestMethod]
        public void Remaining_NeverGoesBelowZero()
        {
            var timer = Minutes(1);
            timer.Start(Now);
            Assert.AreEqual(TimeSpan.Zero, timer.Remaining(Now.AddMinutes(5)));
        }

        [TestMethod]
        public void HasRunOut_OnlyAfterTheEnd()
        {
            var timer = Minutes(1);
            timer.Start(Now);
            Assert.IsFalse(timer.HasRunOut(Now.AddSeconds(59)));
            Assert.IsTrue(timer.HasRunOut(Now.AddSeconds(60)));
            Assert.IsFalse(Minutes(1).HasRunOut(Now)); // not running
        }

        [TestMethod]
        public void Finish_CountsAUse_RemembersWhen_AndResets()
        {
            var timer = Minutes(1);
            timer.Start(Now);
            var end = timer.EndsAt;
            timer.Finish(Now.AddMinutes(2));

            Assert.AreEqual(1, timer.TimesCompleted);
            Assert.AreEqual(end, timer.LastFinishedAt); // when it hit zero, not when it was noticed
            Assert.IsFalse(timer.IsRunning);
        }

        [TestMethod]
        [DataRow(0, 0)]
        [DataRow(15, 25)]
        [DataRow(30, 50)]
        [DataRow(60, 100)]
        [DataRow(90, 100)]
        public void PercentElapsed_ForAOneMinuteTimer(int secondsIn, int expected)
        {
            var timer = Minutes(1);
            timer.Start(Now);
            Assert.AreEqual(expected, timer.PercentElapsed(Now.AddSeconds(secondsIn)));
        }

        [TestMethod]
        [DataRow(0.0, "00:00")]
        [DataRow(59.2, "01:00")] // part seconds round up, like a countdown
        [DataRow(25 * 60.0, "25:00")]
        [DataRow(65 * 60 + 9.0, "1:05:09")]
        public void FormatClock_LooksLikeACountdown(double seconds, string expected)
        {
            Assert.AreEqual(expected, StudyTimer.FormatClock(TimeSpan.FromSeconds(seconds)));
        }

        [TestMethod]
        [DataRow(60, "1 min")]
        [DataRow(25 * 60, "25 min")]
        [DataRow(3600, "1 h")]
        [DataRow(90 * 60, "1 h 30 min")]
        public void FormatLength_ReadableText(int seconds, string expected)
        {
            Assert.AreEqual(expected, StudyTimer.FormatLength(seconds));
        }
    }

    // ---------- Notes ----------
    [TestClass]
    public class StudyNoteTests
    {
        [TestMethod]
        [DataRow("", "Untitled note")]
        [DataRow("   ", "Untitled note")]
        [DataRow("Lecture 7", "Lecture 7")]
        public void DisplayTitle_FallsBackToUntitled(string title, string expected)
        {
            Assert.AreEqual(expected, new StudyNote { Title = title }.DisplayTitle);
        }

        [TestMethod]
        public void Preview_ShortNote_IsTheWholeNote()
        {
            Assert.AreEqual("Quiz Friday!", new StudyNote { Content = "  Quiz Friday!  " }.Preview());
        }

        [TestMethod]
        public void Preview_LongNote_IsCutWithAnEllipsis()
        {
            var note = new StudyNote { Content = new string('a', 300) };
            var preview = note.Preview(180);

            Assert.AreEqual(181, preview.Length);
            StringAssert.EndsWith(preview, "…");
        }
    }

    // ---------- Study room files ----------
    [TestClass]
    public class RoomFileTests
    {
        [TestMethod]
        [DataRow(".pdf", "application/pdf", "PDF", true)]
        [DataRow(".txt", "text/plain; charset=utf-8", "Text", true)]
        [DataRow(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "Word", false)]
        [DataRow(".doc", "application/msword", "Word", false)]
        public void FileTypes_HaveTheRightContentTypeAndLabel(string ext, string contentType, string label, bool opensInBrowser)
        {
            var file = new RoomFile { Extension = ext };
            Assert.AreEqual(contentType, file.ContentType);
            Assert.AreEqual(label, file.TypeLabel);
            Assert.AreEqual(opensInBrowser, file.OpensInBrowser);
        }

        [TestMethod]
        public void UnknownType_IsServedAsAPlainDownload()
        {
            var file = new RoomFile { Extension = ".exe" };
            Assert.AreEqual("application/octet-stream", file.ContentType);
            Assert.IsFalse(file.OpensInBrowser);
        }

        [TestMethod]
        [DataRow("Week 3 slides", ".pdf", "Week 3 slides.pdf")]
        [DataRow("essay.docx", ".docx", "essay.docx")] // no double extension
        [DataRow("NOTES.TXT", ".txt", "NOTES.TXT")]
        public void DownloadName_AddsTheExtensionOnlyWhenMissing(string title, string ext, string expected)
        {
            Assert.AreEqual(expected, new RoomFile { Title = title, Extension = ext }.DownloadName);
        }

        [TestMethod]
        [DataRow(500L, "500 bytes")]
        [DataRow(2048L, "2 KB")]
        [DataRow(1572864L, "1.5 MB")]
        [DataRow(26L * 1024 * 1024, "26 MB")]
        public void FormatSize_ReadableText(long bytes, string expected)
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("en-US");
                Assert.AreEqual(expected, RoomFile.FormatSize(bytes));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [TestMethod]
        public void AcceptAttribute_ListsEveryAllowedType()
        {
            foreach (var ext in new[] { ".pdf", ".docx", ".doc", ".txt" })
                StringAssert.Contains(RoomFile.AcceptAttribute, ext);
        }

        [TestMethod]
        [DataRow("lecture.pdf", 1000L)]
        [DataRow("LECTURE.PDF", 1000L)] // extension case doesn't matter
        [DataRow("essay.docx", 1000L)]
        [DataRow("old.doc", 1000L)]
        [DataRow("notes.txt", 1L)]
        [DataRow("exactly-limit.pdf", RoomFile.MaxSizeBytes)]
        public void CheckFile_AcceptsAllowedFiles(string name, long size)
        {
            Assert.IsNull(RoomFileService.CheckFile(name, size));
        }

        [TestMethod]
        [DataRow("photo.png", 1000L, "isn't a PDF")]
        [DataRow("program.exe", 1000L, "isn't a PDF")]
        [DataRow("no-extension", 1000L, "isn't a PDF")]
        [DataRow("empty.pdf", 0L, "is empty")]
        [DataRow("huge.pdf", RoomFile.MaxSizeBytes + 1, "the limit is 25 MB")]
        public void CheckFile_RejectsWithAHelpfulMessage(string name, long size, string messagePart)
        {
            var message = RoomFileService.CheckFile(name, size);
            Assert.IsNotNull(message);
            StringAssert.Contains(message!, messagePart);
        }
    }

    // ---------- Study rooms ----------
    [TestClass]
    public class StudyRoomTests
    {
        [TestMethod]
        public void Safe_KeepsAColorFromTheList()
        {
            foreach (var (hex, _) in StudyRoomColors.All)
                Assert.AreEqual(hex, StudyRoomColors.Safe(hex));
        }

        [TestMethod]
        [DataRow((string?)null)]
        [DataRow("")]
        [DataRow("#123456")]
        [DataRow("red; background: url(evil)")] // never lets odd text into a style attribute
        public void Safe_FallsBackToTheDefaultColor(string? color)
        {
            Assert.AreEqual(StudyRoomColors.Default, StudyRoomColors.Safe(color));
        }

        [TestMethod]
        public void NewRoom_GetsAnIdAndTheDefaultColor()
        {
            var room = new StudyRoom { Name = "Math 101" };
            Assert.IsFalse(string.IsNullOrWhiteSpace(room.Id));
            Assert.AreEqual(StudyRoomColors.Default, room.Color);
        }

        [TestMethod]
        public void RoomContents_IsEmpty_OnlyWhenNothingIsInTheRoom()
        {
            Assert.IsTrue(new RoomContents(0, 0, 0, 0).IsEmpty);
            Assert.IsFalse(new RoomContents(0, 1, 0, 0).IsEmpty);
            Assert.IsFalse(new RoomContents(0, 0, 0, 2).IsEmpty);
        }
    }

    // ---------- "Delete all" warning popup ----------
    [TestClass]
    public class DeleteSummaryTests
    {
        [TestMethod]
        [DataRow(0, "timers")]
        [DataRow(1, "timer")]
        [DataRow(2, "timers")]
        public void Label_IsSingularOnlyForOne(int count, string expected)
        {
            Assert.AreEqual(expected, new DeleteCount(count, "timer", "timers").Label);
        }

        [TestMethod]
        public void IsEmpty_WhenEveryCountIsZeroAndThereAreNoNotes()
        {
            var summary = new DeleteSummary(new[] { new DeleteCount(0, "room", "rooms"), new DeleteCount(0, "file", "files") });
            Assert.IsTrue(summary.IsEmpty);
        }

        [TestMethod]
        public void IsNotEmpty_WhenAnythingWouldBeDeleted()
        {
            Assert.IsFalse(new DeleteSummary(new[] { new DeleteCount(3, "tracker", "trackers") }).IsEmpty);
        }

        [TestMethod]
        public void IsNotEmpty_WhenOnlyNotesAreAffected()
        {
            // Notes alone still matter: the popup must ask whether to keep or delete them.
            Assert.IsFalse(new DeleteSummary(new[] { new DeleteCount(0, "room", "rooms") }, Notes: 2).IsEmpty);
        }
    }
}
