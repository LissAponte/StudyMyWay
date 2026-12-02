using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class NoteTests
    {
        [TestMethod]
        public void NoteKeepsItsTitle()
        {
            var note = new StudyNote { Title = "Lecture 7 - derivatives" };
            Assert.AreEqual("Lecture 7 - derivatives", note.DisplayTitle);
        }

        [TestMethod]
        public void NoteWithoutTitleIsUntitled()
        {
            var note = new StudyNote { Title = "" };
            Assert.AreEqual("Untitled note", note.DisplayTitle);
        }

        [TestMethod]
        public void ShortNotePreviewIsWholeNote()
        {
            var note = new StudyNote { Content = "Quiz Friday!" };
            Assert.AreEqual("Quiz Friday!", note.Preview());
        }

        [TestMethod]
        public void LongNotePreviewIsCut()
        {
            var note = new StudyNote { Content = new string('a', 300) };
            Assert.AreEqual(181, note.Preview(180).Length);
        }

        [TestMethod]
        public void NoteCanBeInAStudyRoom()
        {
            var room = new StudyRoom { Name = "Math 101" };
            var note = new StudyNote { Title = "Lecture 7", StudyRoomId = room.Id };
            Assert.AreEqual(room.Id, note.StudyRoomId);
        }

        [TestMethod]
        public void NoteNeedsATitle()
        {
            Assert.IsNotNull(StudyNote.Check("", "Quiz Friday!"));
        }

        [TestMethod]
        public void NoteNeedsText()
        {
            Assert.IsNotNull(StudyNote.Check("Lecture 7", ""));
        }

        [TestMethod]
        public void NoteWithOnlySpacesIsEmpty()
        {
            Assert.IsNotNull(StudyNote.Check("   ", "   "));
        }

        [TestMethod]
        public void NoteWithTitleAndTextIsValid()
        {
            Assert.IsNull(StudyNote.Check("Lecture 7", "Quiz Friday!"));
        }

        [TestMethod]
        public void NoteTitleCanBe30Characters()
        {
            Assert.IsNull(StudyNote.Check(new string('a', 30), "Quiz Friday!"));
        }

        [TestMethod]
        public void NoteTitleCannotBe31Characters()
        {
            Assert.IsNotNull(StudyNote.Check(new string('a', 31), "Quiz Friday!"));
        }

        [TestMethod]
        public void NoteCanBe500Characters()
        {
            Assert.IsNull(StudyNote.Check("Lecture 7", new string('a', 500)));
        }

        [TestMethod]
        public void NoteCannotBe501Characters()
        {
            Assert.IsNotNull(StudyNote.Check("Lecture 7", new string('a', 501)));
        }

        [TestMethod]
        public void RoomWith49NotesHasSpace()
        {
            Assert.IsNull(NoteService.CheckRoomHasSpace(49));
        }

        [TestMethod]
        public void RoomWith50NotesIsFull()
        {
            Assert.IsNotNull(NoteService.CheckRoomHasSpace(50));
        }
    }
}
