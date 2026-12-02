using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class ProgressTrackerTests
    {
        private readonly DateTime start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        private readonly DateTime today = new DateTime(2026, 12, 1);

        [TestMethod]
        public void NewTrackerStartsAtZero()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay" };
            Assert.AreEqual(0, tracker.Percent);
        }

        [TestMethod]
        public void SliderSetsPercent()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay", ManualPercent = 40 };
            Assert.AreEqual(40, tracker.Percent);
        }

        [TestMethod]
        public void SliderCannotGoOver100()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay", ManualPercent = 150 };
            Assert.AreEqual(100, tracker.Percent);
        }

        [TestMethod]
        public void TodoListSetsPercent()
        {
            var tracker = new AssignmentTracker { Title = "Chapter 4 problem set" };
            tracker.Tasks.Add(new TrackerTask { Text = "Odd problems", Done = true });
            tracker.Tasks.Add(new TrackerTask { Text = "Even problems", Done = false });
            tracker.Tasks.Add(new TrackerTask { Text = "Check answers", Done = false });
            Assert.AreEqual(33, tracker.Percent);
        }

        [TestMethod]
        public void CompleteWhenAllTodosDone()
        {
            var tracker = new AssignmentTracker { Title = "Chapter 4 problem set" };
            tracker.Tasks.Add(new TrackerTask { Text = "Odd problems", Done = true });
            tracker.Tasks.Add(new TrackerTask { Text = "Even problems", Done = true });
            Assert.IsTrue(tracker.IsComplete);
        }

        [TestMethod]
        public void NotCompleteWithTodosLeft()
        {
            var tracker = new AssignmentTracker { Title = "Chapter 4 problem set" };
            tracker.Tasks.Add(new TrackerTask { Text = "Odd problems", Done = true });
            tracker.Tasks.Add(new TrackerTask { Text = "Even problems", Done = false });
            Assert.IsFalse(tracker.IsComplete);
        }

        [TestMethod]
        public void TimeWorkedIsSaved()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay" };
            tracker.StartWork(start);
            tracker.StopWork(start.AddMinutes(10));
            Assert.AreEqual(600, tracker.SecondsSpent);
        }

        [TestMethod]
        public void TimeWorkedAddsUp()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay" };
            tracker.StartWork(start);
            tracker.StopWork(start.AddMinutes(10));
            tracker.StartWork(start.AddHours(1));
            tracker.StopWork(start.AddHours(1).AddMinutes(5));
            Assert.AreEqual(900, tracker.SecondsSpent);
        }

        [TestMethod]
        public void TimerStopsWhenLastTodoIsDone()
        {
            var tracker = new AssignmentTracker { Title = "Chapter 4 problem set" };
            tracker.Tasks.Add(new TrackerTask { Text = "Odd problems", Done = false });
            tracker.StartWork(start);
            tracker.Tasks[0].Done = true;
            tracker.StopIfComplete(start.AddMinutes(3));
            Assert.IsFalse(tracker.IsWorking);
        }

        [TestMethod]
        public void FinishedTrackerCannotStartTimer()
        {
            var tracker = new AssignmentTracker { Title = "Capstone essay", ManualPercent = 100 };
            tracker.StartWork(start);
            Assert.IsFalse(tracker.IsWorking);
        }

        [TestMethod]
        public void TimeWorkedIsReadable()
        {
            Assert.AreEqual("2h 15m", AssignmentTracker.FormatDuration(TimeSpan.FromMinutes(135)));
        }

        [TestMethod]
        public void UnfinishedTrackersSortFirst()
        {
            var done = new AssignmentTracker { Title = "Done", ManualPercent = 100 };
            var notDone = new AssignmentTracker { Title = "Not done" };
            var sorted = ProgressTrackerService.Sort(new[] { done, notDone });
            Assert.AreEqual("Not done", sorted[0].Title);
        }

        [TestMethod]
        public void DueDateIsOptional()
        {
            Assert.IsNull(AssignmentTracker.CheckDueDate(null, today));
        }

        [TestMethod]
        public void DueDateNextWeekIsValid()
        {
            Assert.IsNull(AssignmentTracker.CheckDueDate(today.AddDays(7), today));
        }

        [TestMethod]
        public void DueDateTenYearsAgoIsValid()
        {
            Assert.IsNull(AssignmentTracker.CheckDueDate(new DateTime(2016, 1, 1), today));
        }

        [TestMethod]
        public void DueDateElevenYearsAgoIsNotValid()
        {
            Assert.IsNotNull(AssignmentTracker.CheckDueDate(new DateTime(2015, 12, 31), today));
        }

        [TestMethod]
        public void DueDateTenYearsAheadIsValid()
        {
            Assert.IsNull(AssignmentTracker.CheckDueDate(new DateTime(2036, 12, 31), today));
        }

        [TestMethod]
        public void DueDateElevenYearsAheadIsNotValid()
        {
            Assert.IsNotNull(AssignmentTracker.CheckDueDate(new DateTime(2037, 1, 1), today));
        }

        [TestMethod]
        public void TrackerNeedsAName()
        {
            Assert.IsNotNull(AssignmentTracker.Check("", null, today));
        }

        [TestMethod]
        public void TrackerNameCannotBe31Characters()
        {
            Assert.IsNotNull(AssignmentTracker.Check(new string('a', 31), null, today));
        }

        [TestMethod]
        public void TrackerWithNameAndDueDateIsValid()
        {
            Assert.IsNull(AssignmentTracker.Check("Capstone essay", today.AddDays(14), today));
        }

        [TestMethod]
        public void RoomWith19TrackersHasSpace()
        {
            Assert.IsNull(ProgressTrackerService.CheckRoomHasSpace(19));
        }

        [TestMethod]
        public void RoomWith20TrackersIsFull()
        {
            Assert.IsNotNull(ProgressTrackerService.CheckRoomHasSpace(20));
        }
    }
}
