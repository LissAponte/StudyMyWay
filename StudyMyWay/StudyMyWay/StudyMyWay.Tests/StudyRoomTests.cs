using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
using StudyMyWay.Components.Shared;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class StudyRoomTests
    {
        [TestMethod]
        public void NewRoomGetsAnId()
        {
            var room = new StudyRoom { Name = "Math 101" };
            Assert.IsFalse(string.IsNullOrWhiteSpace(room.Id));
        }

        [TestMethod]
        public void NewRoomGetsDefaultColor()
        {
            var room = new StudyRoom { Name = "Math 101" };
            Assert.AreEqual(StudyRoomColors.Default, room.Color);
        }

        [TestMethod]
        public void UnknownColorFallsBackToDefault()
        {
            Assert.AreEqual(StudyRoomColors.Default, StudyRoomColors.Safe("red; background: url(evil)"));
        }

        [TestMethod]
        public void EmptyRoomIsEmpty()
        {
            var contents = new RoomContents(0, 0, 0, 0);
            Assert.IsTrue(contents.IsEmpty);
        }

        [TestMethod]
        public void RoomWithFilesIsNotEmpty()
        {
            var contents = new RoomContents(0, 2, 0, 0);
            Assert.IsFalse(contents.IsEmpty);
        }

        [TestMethod]
        public void DeleteAllPopupSaysOneTimer()
        {
            var count = new DeleteCount(1, "timer", "timers");
            Assert.AreEqual("timer", count.Label);
        }

        [TestMethod]
        public void DeleteAllPopupSaysManyTimers()
        {
            var count = new DeleteCount(3, "timer", "timers");
            Assert.AreEqual("timers", count.Label);
        }
    }
}
