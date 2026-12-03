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

        [TestMethod]
        public void UppercaseExtensionIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("NOTES.PDF", 1000));
        }

        [TestMethod]
        public void OldWordFileIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("essay.doc", 1000));
        }

        [TestMethod]
        public void FileWithoutExtensionIsNotAllowed()
        {
            Assert.IsNotNull(RoomFileService.CheckFile("notes", 1000));
        }

        [TestMethod]
        public void FileOfExactly25MBIsAllowed()
        {
            Assert.IsNull(RoomFileService.CheckFile("slides.pdf", RoomFile.MaxSizeBytes));
        }

        [TestMethod]
        public void WordFileDownloadsInsteadOfOpening()
        {
            Assert.IsFalse(new RoomFile { Extension = ".docx" }.OpensInBrowser);
        }

        [TestMethod]
        public void UnknownTypeIsSafeDownload()
        {
            var file = new RoomFile { Extension = ".exe" };
            Assert.AreEqual("application/octet-stream", file.ContentType);
            Assert.AreEqual("File", file.TypeLabel);
        }

        [TestMethod]
        public void DownloadNameDoesNotRepeatExtension()
        {
            var file = new RoomFile { Title = "notes.txt", Extension = ".txt" };
            Assert.AreEqual("notes.txt", file.DownloadName);
        }

        [TestMethod]
        public void SmallFileSizeIsInBytes()
        {
            Assert.AreEqual("500 bytes", RoomFile.FormatSize(500));
        }

        [TestMethod]
        public void LargeFileSizeIsInMB()
        {
            Assert.AreEqual("3 MB", RoomFile.FormatSize(3 * 1024 * 1024));
        }

        [TestMethod]
        public void UploadBoxAcceptsEveryAllowedType()
        {
            foreach (var ext in new[] { ".pdf", ".docx", ".doc", ".txt" })
                StringAssert.Contains(RoomFile.AcceptAttribute, ext);
        }

        [TestMethod]
        public void ClipTrimsSpaces()
        {
            Assert.AreEqual("Math", Limits.Clip("   Math   "));
        }

        [TestMethod]
        public void ClipDoesNotEndWithASpace()
        {
            Assert.AreEqual("abc", Limits.Clip("abc def", 4));
        }
    }
}
