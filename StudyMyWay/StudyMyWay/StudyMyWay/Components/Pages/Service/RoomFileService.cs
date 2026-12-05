using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    // Saves study room files: details in the "RoomFiles" collection, bytes in GridFS.
    public sealed class RoomFileService
    {
        private readonly IMongoCollection<RoomFile> _files;
        private readonly GridFSBucket _bucket;
        private readonly CurrentUser _user;

        public RoomFileService(IMongoDatabase database, CurrentUser user)
        {
            _user = user;
            _files = database.GetCollection<RoomFile>("RoomFiles");
            _bucket = new GridFSBucket(database, new GridFSBucketOptions { BucketName = "roomfiles" });
        }

        public async Task<List<RoomFile>> GetForRoomAsync(string roomId)
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var files = await _files.Find(f => f.OwnerId == me && f.StudyRoomId == roomId).ToListAsync();
            return files.OrderByDescending(f => f.UpdatedAt).ToList();
        }

        public async Task<RoomFile?> GetAsync(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out _))
                return null;
            var me = await _user.GetIdAsync();
            if (me is null) return null;
            return await _files.Find(f => f.Id == id && f.OwnerId == me).FirstOrDefaultAsync();
        }

        // Returns an error message, or null if the file can be accepted.
        public static string? CheckFile(string fileName, long size)
        {
            var ext = Path.GetExtension(fileName);
            if (!RoomFile.Types.ContainsKey(ext))
                return SharedResource.Get("\"{0}\" isn't a PDF, Word (.doc/.docx) or .txt file.", fileName);
            if (size <= 0)
                return SharedResource.Get("\"{0}\" is empty.", fileName);
            if (size > RoomFile.MaxSizeBytes)
                return SharedResource.Get("\"{0}\" is {1}; the limit is {2}.", fileName, RoomFile.FormatSize(size), RoomFile.FormatSize(RoomFile.MaxSizeBytes));
            return null;
        }

        public async Task<RoomFile> UploadAsync(string roomId, string fileName, Stream content)
        {
            var me = await _user.RequireIdAsync();
            var (gridFsId, size, ext) = await StoreAsync(fileName, content);
            var file = new RoomFile
            {
                OwnerId = me,
                StudyRoomId = roomId,
                Title = Limits.Clip(Path.GetFileNameWithoutExtension(fileName)),
                OriginalFileName = fileName,
                Extension = ext,
                SizeBytes = size,
                GridFsId = gridFsId,
            };
            if (file.Title.Length == 0) file.Title = SharedResource.Get("Untitled");
            await _files.InsertOneAsync(file);
            return file;
        }

        // Rename or move to another room.
        public async Task SaveAsync(RoomFile file)
        {
            var me = await _user.RequireIdAsync();
            file.OwnerId = me;
            file.UpdatedAt = DateTime.UtcNow;
            await _files.ReplaceOneAsync(f => f.Id == file.Id && f.OwnerId == me, file);
        }

        // Upload a new version; the title and room stay the same.
        public async Task ReplaceContentAsync(RoomFile file, string fileName, Stream content)
        {
            // Only the owner's own file (the old contents get deleted below).
            var mine = await GetAsync(file.Id) ?? throw new UnauthorizedAccessException("That file isn't yours.");
            file.GridFsId = mine.GridFsId;
            var oldGridFsId = file.GridFsId;
            var (gridFsId, size, ext) = await StoreAsync(fileName, content);

            file.GridFsId = gridFsId;
            file.SizeBytes = size;
            file.Extension = ext;
            file.OriginalFileName = fileName;
            await SaveAsync(file);
            await DeleteContentAsync(oldGridFsId);
        }

        public async Task DeleteAsync(RoomFile file)
        {
            // Look it up again by owner, so nobody can delete another user's file contents.
            var mine = await GetAsync(file.Id);
            if (mine is null) return;
            await DeleteContentAsync(mine.GridFsId);
            await _files.DeleteOneAsync(f => f.Id == mine.Id && f.OwnerId == mine.OwnerId);
        }

        public async Task<int> DeleteForRoomAsync(string roomId)
        {
            var files = await GetForRoomAsync(roomId);
            foreach (var file in files)
                await DeleteAsync(file);
            return files.Count;
        }

        // The file's bytes, for the /files/{id} open/download address.
        public async Task<Stream> OpenContentAsync(RoomFile file) =>
            await _bucket.OpenDownloadStreamAsync(ObjectId.Parse(file.GridFsId));

        private async Task<(string GridFsId, long Size, string Extension)> StoreAsync(string fileName, Stream content)
        {
            // Read it all first (max 25 MB) so the size and the file's first bytes can be checked.
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer);

            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            var error = CheckFile(fileName, buffer.Length) ?? CheckSignature(ext, buffer.GetBuffer(), buffer.Length);
            if (error is not null)
                throw new InvalidDataException(error);

            buffer.Position = 0;
            var id = await _bucket.UploadFromStreamAsync(fileName, buffer);
            return (id.ToString(), buffer.Length, ext);
        }

        // Make sure a ".pdf" really is a PDF (and so on), not some other file renamed.
        private static string? CheckSignature(string ext, byte[] bytes, long length)
        {
            bool StartsWith(params byte[] sig) => length >= sig.Length && sig.Select((b, i) => bytes[i] == b).All(x => x);

            var ok = ext switch
            {
                ".pdf" => StartsWith(0x25, 0x50, 0x44, 0x46),                          // %PDF
                ".docx" => StartsWith(0x50, 0x4B, 0x03, 0x04),                         // zip (Office Open XML)
                ".doc" => StartsWith(0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),  // old Office format
                ".txt" => StartsWith(0xFF, 0xFE) || StartsWith(0xFE, 0xFF)              // UTF-16 text (Notepad "Unicode")
                          || !bytes.Take((int)Math.Min(length, 8000)).Contains((byte)0), // otherwise: no binary data
                _ => false,
            };
            return ok ? null : SharedResource.Get("This doesn't look like a real {0} file.", ext);
        }

        private async Task DeleteContentAsync(string gridFsId)
        {
            if (!ObjectId.TryParse(gridFsId, out var id)) return;
            try
            {
                await _bucket.DeleteAsync(id);
            }
            catch (GridFSFileNotFoundException)
            {
                // Already gone; nothing to clean up.
            }
        }
    }
}
