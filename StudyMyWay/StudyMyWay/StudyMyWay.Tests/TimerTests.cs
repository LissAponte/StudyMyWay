using StudyMyWay.Components.Model;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class TimerTests
    {
        private readonly DateTime now = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        [TestMethod]
        public void NewTimerIsNotRunning()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            Assert.IsFalse(timer.IsRunning);
        }

        [TestMethod]
        public void NewTimerHasFullTimeLeft()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            Assert.AreEqual(TimeSpan.FromMinutes(25), timer.Remaining(now));
        }

        [TestMethod]
        public void TimerCountsDown()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            Assert.AreEqual(TimeSpan.FromMinutes(24), timer.Remaining(now.AddMinutes(1)));
        }

        [TestMethod]
        public void PausedTimerKeepsTimeLeft()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            timer.Pause(now.AddMinutes(10));
            Assert.AreEqual(TimeSpan.FromMinutes(15), timer.Remaining(now.AddHours(2)));
        }

        [TestMethod]
        public void ResetGoesBackToFullTime()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            timer.Reset();
            Assert.AreEqual(TimeSpan.FromMinutes(25), timer.Remaining(now.AddMinutes(5)));
        }

        [TestMethod]
        public void TimeLeftNeverGoesBelowZero()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 5 * 60 };
            timer.Start(now);
            Assert.AreEqual(TimeSpan.Zero, timer.Remaining(now.AddMinutes(30)));
        }

        [TestMethod]
        public void TimerRunsOutAtTheEnd()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 5 * 60 };
            timer.Start(now);
            Assert.IsTrue(timer.HasRunOut(now.AddMinutes(5)));
        }

        [TestMethod]
        public void FinishedTimerCountsAsCompleted()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 5 * 60 };
            timer.Start(now);
            timer.Finish(now.AddMinutes(5));
            Assert.AreEqual(1, timer.TimesCompleted);
        }

        [TestMethod]
        public void ClockShowsMinutesAndSeconds()
        {
            Assert.AreEqual("25:00", StudyTimer.FormatClock(TimeSpan.FromMinutes(25)));
        }

        [TestMethod]
        public void LengthIsReadable()
        {
            Assert.AreEqual("1 h 30 min", StudyTimer.FormatLength(90 * 60));
        }

        [TestMethod]
        public void PausedTimerIsPausedNotRunning()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            timer.Pause(now.AddMinutes(5));
            Assert.IsTrue(timer.IsPaused);
            Assert.IsFalse(timer.IsRunning);
        }

        [TestMethod]
        public void ResumedTimerCarriesOnFromWhereItPaused()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            timer.Pause(now.AddMinutes(10));
            timer.Start(now.AddHours(1));
            Assert.AreEqual(TimeSpan.FromMinutes(10), timer.Remaining(now.AddHours(1).AddMinutes(5)));
        }

        [TestMethod]
        public void StartingARunningTimerDoesNotRestartIt()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            timer.Start(now.AddMinutes(5));
            Assert.AreEqual(TimeSpan.FromMinutes(20), timer.Remaining(now.AddMinutes(5)));
        }

        [TestMethod]
        public void PausingAStoppedTimerDoesNothing()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Pause(now);
            Assert.IsFalse(timer.IsPaused);
        }

        [TestMethod]
        public void TimerHasNotRunOutBeforeTheEnd()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            timer.Start(now);
            Assert.IsFalse(timer.HasRunOut(now.AddMinutes(24)));
        }

        [TestMethod]
        public void StoppedTimerNeverRunsOut()
        {
            var timer = new StudyTimer { Title = "Pomodoro focus", DurationSeconds = 25 * 60 };
            Assert.IsFalse(timer.HasRunOut(now.AddDays(1)));
        }

        [TestMethod]
        public void NewTimerIsZeroPercentDone()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 10 * 60 };
            Assert.AreEqual(0, timer.PercentElapsed(now));
        }

        [TestMethod]
        public void HalfwayTimerIsFiftyPercentDone()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 10 * 60 };
            timer.Start(now);
            Assert.AreEqual(50, timer.PercentElapsed(now.AddMinutes(5)));
        }

        [TestMethod]
        public void PercentDoneStopsAt100()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 10 * 60 };
            timer.Start(now);
            Assert.AreEqual(100, timer.PercentElapsed(now.AddHours(1)));
        }

        [TestMethod]
        public void FinishedTimerRemembersWhenItEnded()
        {
            var timer = new StudyTimer { Title = "Short break", DurationSeconds = 10 * 60 };
            timer.Start(now);
            timer.Finish(now.AddMinutes(11));
            Assert.AreEqual(now.AddMinutes(10), timer.LastFinishedAt);
            Assert.IsFalse(timer.IsRunning);
        }

        [TestMethod]
        public void ClockShowsHoursForLongTimers()
        {
            Assert.AreEqual("1:05:00", StudyTimer.FormatClock(TimeSpan.FromMinutes(65)));
        }

        [TestMethod]
        public void ClockRoundsUpPartSeconds()
        {
            Assert.AreEqual("01:00", StudyTimer.FormatClock(TimeSpan.FromSeconds(59.2)));
        }

        [TestMethod]
        public void LengthInWholeHoursHasNoMinutes()
        {
            Assert.AreEqual("2 h", StudyTimer.FormatLength(2 * 60 * 60));
        }

        [TestMethod]
        public void ShortLengthIsInMinutes()
        {
            Assert.AreEqual("5 min", StudyTimer.FormatLength(5 * 60));
        }
    }
}
