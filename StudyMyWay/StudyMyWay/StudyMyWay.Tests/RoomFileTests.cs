using StudyMyWay.Components.Model;
using StudyMyWay.Components.Pages.Service;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class RoomFileTests
    {
        [TestMethod]
        public void PdfIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("lecture.pdf", 1000));
        }

        [TestMethod]
        public void WordFileIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("essay.docx", 1000));
        }

        [TestMethod]
        public void TextFileIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("notes.txt", 1000));
        }

        [TestMethod]
        public void ImageIsNotAllowed()
        {
            Assert.IsNotNull(RoomFileService.CheckFile("photo.png", 1000));
        }

        [TestMethod]
        public void EmptyFileIsNotAllowed()
        {
            Assert.IsNotNull(RoomFileService.CheckFile("empty.pdf", 0));
        }

        [TestMethod]
        public void FileOver25MBIsNotAllowed()
        {
            Assert.IsNotNull(RoomFileService.CheckFile("huge.pdf", RoomFile.MaxSizeBytes + 1));
        }

        [TestMethod]
        public void PdfOpensInBrowser()
        {
            var file = new RoomFile { Title = "Week 3 slides", Extension = ".pdf" };
            Assert.IsTrue(file.OpensInBrowser);
        }

        [TestMethod]
        public void DownloadNameHasExtension()
        {
            var file = new RoomFile { Title = "Week 3 slides", Extension = ".pdf" };
            Assert.AreEqual("Week 3 slides.pdf", file.DownloadName);
        }

        [TestMethod]
        public void FileSizeIsReadable()
        {
            Assert.AreEqual("2 KB", RoomFile.FormatSize(2048));
        }

        [TestMethod]
        public void LongFileNameIsCutTo30Characters()
        {
            var title = Limits.Clip("Week 3 lecture slides final version 2");
            Assert.AreEqual(30, title.Length);
        }

        [TestMethod]
        public void ShortFileNameIsNotChanged()
        {
            Assert.AreEqual("Week 3 slides", Limits.Clip("Week 3 slides"));
        }
    }
}
