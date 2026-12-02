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
    }
}
