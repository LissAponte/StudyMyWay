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

        [TestMethod]
        public void PreviewTrimsSpaces()
        {
            var note = new StudyNote { Title = "Bio", Content = "   cells   " };
            Assert.AreEqual("cells", note.Preview());
        }

        [TestMethod]
        public void PreviewAtExactLimitIsNotCut()
        {
            var note = new StudyNote { Title = "Bio", Content = new string('a', 180) };
            Assert.AreEqual(new string('a', 180), note.Preview());
        }

        [TestMethod]
        public void CutPreviewDoesNotEndWithASpace()
        {
            var note = new StudyNote { Title = "Bio", Content = "Hello world" };
            Assert.AreEqual("Hello…", note.Preview(6));
        }

        [TestMethod]
        public void NoteWithBlankTitleIsUntitled()
        {
            var note = new StudyNote { Title = "   ", Content = "cells" };
            Assert.AreEqual("Untitled note", note.DisplayTitle);
        }

        [TestMethod]
        public void SpacesAroundNoteTitleDontCount()
        {
            Assert.IsNull(StudyNote.Check("  " + new string('a', 30) + "  ", "cells"));
        }

        [TestMethod]
        public void MissingTitleIsReportedBeforeMissingText()
        {
            Assert.AreEqual("Give the note a title.", StudyNote.Check("", ""));
        }
    }
}
