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

        [TestMethod]
        public void SliderCannotGoBelowZero()
        {
            var tracker = new AssignmentTracker { Title = "Essay", ManualPercent = -5 };
            Assert.AreEqual(0, tracker.Percent);
        }

        [TestMethod]
        public void PercentFromTodosIsRounded()
        {
            var tracker = new AssignmentTracker
            {
                Title = "Essay",
                Tasks = { new TrackerTask { Text = "Outline", Done = true }, new TrackerTask { Text = "Draft" }, new TrackerTask { Text = "Edit" } },
            };
            Assert.AreEqual(33, tracker.Percent);
        }

        [TestMethod]
        public void TodoListWinsOverSlider()
        {
            var tracker = new AssignmentTracker
            {
                Title = "Essay",
                ManualPercent = 100,
                Tasks = { new TrackerTask { Text = "Draft" } },
            };
            Assert.AreEqual(0, tracker.Percent);
            Assert.IsFalse(tracker.IsComplete);
        }

        [TestMethod]
        public void TimeWorkedIncludesTheCurrentSession()
        {
            var start = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
            var tracker = new AssignmentTracker { Title = "Essay", SecondsSpent = 60 };
            tracker.StartWork(start);
            Assert.AreEqual(TimeSpan.FromMinutes(3), tracker.TimeSpent(start.AddMinutes(2)));
        }

        [TestMethod]
        public void StoppingWhenNotWorkingAddsNoTime()
        {
            var tracker = new AssignmentTracker { Title = "Essay" };
            tracker.StopWork(new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc));
            Assert.AreEqual(0, tracker.SecondsSpent);
        }

        [TestMethod]
        public void ClockGoingBackwardsAddsNoTime()
        {
            var start = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
            var tracker = new AssignmentTracker { Title = "Essay" };
            tracker.StartWork(start);
            tracker.StopWork(start.AddMinutes(-5));
            Assert.AreEqual(0, tracker.SecondsSpent);
            Assert.IsFalse(tracker.IsWorking);
        }

        [TestMethod]
        public void UnfinishedTrackerKeepsWorking()
        {
            var start = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
            var tracker = new AssignmentTracker { Title = "Essay", Tasks = { new TrackerTask { Text = "Draft" } } };
            tracker.StartWork(start);
            Assert.IsFalse(tracker.StopIfComplete(start.AddMinutes(30)));
            Assert.IsTrue(tracker.IsWorking);
        }

        [TestMethod]
        public void ShortTimeWorkedIsInSeconds()
        {
            Assert.AreEqual("45s", AssignmentTracker.FormatDuration(TimeSpan.FromSeconds(45)));
        }

        [TestMethod]
        public void TimeWorkedInMinutesShowsSeconds()
        {
            Assert.AreEqual("12m 05s", AssignmentTracker.FormatDuration(new TimeSpan(0, 12, 5)));
        }

        [TestMethod]
        public void SoonestDueDateSortsFirst()
        {
            var later = new AssignmentTracker { Title = "Later", DueDate = new DateTime(2026, 12, 20) };
            var sooner = new AssignmentTracker { Title = "Sooner", DueDate = new DateTime(2026, 12, 5) };
            var sorted = ProgressTrackerService.Sort(new[] { later, sooner });
            Assert.AreSame(sooner, sorted[0]);
        }

        [TestMethod]
        public void TrackersWithoutDueDateSortAfterDatedOnes()
        {
            var noDate = new AssignmentTracker { Title = "Someday" };
            var dated = new AssignmentTracker { Title = "Dated", DueDate = new DateTime(2030, 1, 1) };
            var sorted = ProgressTrackerService.Sort(new[] { noDate, dated });
            Assert.AreSame(dated, sorted[0]);
        }

        [TestMethod]
        public void SameDueDateSortsNewestFirst()
        {
            var due = new DateTime(2026, 12, 10);
            var older = new AssignmentTracker { Title = "Older", DueDate = due, CreatedAt = new DateTime(2026, 11, 1) };
            var newer = new AssignmentTracker { Title = "Newer", DueDate = due, CreatedAt = new DateTime(2026, 11, 20) };
            var sorted = ProgressTrackerService.Sort(new[] { older, newer });
            Assert.AreSame(newer, sorted[0]);
        }

        [TestMethod]
        public void TrackerNameOfOnlySpacesIsNotValid()
        {
            Assert.AreEqual("Give the tracker a name.", AssignmentTracker.Check("   ", null, new DateTime(2026, 12, 2)));
        }

        [TestMethod]
        public void SpacesAroundTrackerNameDontCount()
        {
            Assert.IsNull(AssignmentTracker.Check("  " + new string('a', 30) + "  ", null, new DateTime(2026, 12, 2)));
        }

        [TestMethod]
        public void FirstDayOfEarliestYearIsValid()
        {
            Assert.IsNull(AssignmentTracker.CheckDueDate(new DateTime(2016, 1, 1), new DateTime(2026, 12, 2)));
        }

        [TestMethod]
        public void DayBeforeEarliestYearSaysWhichYears()
        {
            Assert.AreEqual("Pick a due date between 2016 and 2036.",
                AssignmentTracker.CheckDueDate(new DateTime(2015, 12, 31), new DateTime(2026, 12, 2)));
        }
    }
}
