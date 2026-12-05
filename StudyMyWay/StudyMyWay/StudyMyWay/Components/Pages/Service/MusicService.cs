using MongoDB.Bson;
using MongoDB.Driver;
using StudyMyWay.Components.Model;

namespace StudyMyWay.Components.Pages.Service
{
    // Each user's saved music links, and which one is loaded in the music bar.
    public sealed class MusicService
    {
        private readonly IMongoCollection<MusicLink> _links;
        private readonly CurrentUser _user;

        public MusicService(IMongoDatabase database, CurrentUser user)
        {
            _links = database.GetCollection<MusicLink>("MusicLinks");
            _user = user;
        }

        // The Music page and the music bar share this service (one per browser tab),
        // so picking a song on the page updates the bar right away.
        public event Action? Changed;

        public async Task<List<MusicLink>> GetAllAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return new();
            var links = await _links.Find(l => l.OwnerId == me).ToListAsync();
            return links.OrderByDescending(l => l.CreatedAt).ToList();
        }

        // What the music bar should show, or null for no music.
        public async Task<MusicLink?> GetCurrentAsync()
        {
            var me = await _user.GetIdAsync();
            if (me is null) return null;
            return await _links.Find(l => l.OwnerId == me && l.IsCurrent).FirstOrDefaultAsync();
        }

        // Checks the link and saves it. Throws LimitException with a message for the user.
        public async Task<MusicLink> AddAsync(string pasted, string? title)
        {
            var me = await _user.RequireIdAsync();
            var link = MusicLink.Parse(pasted, out var error) ?? throw new LimitException(error!);

            if (await _links.CountDocumentsAsync(l => l.OwnerId == me) >= MusicLink.MaxPerUser)
                throw new LimitException(SharedResource.Get("You can save up to {0} music links. Delete one first.", MusicLink.MaxPerUser));

            link.OwnerId = me;
            link.Title = string.IsNullOrWhiteSpace(title)
                ? $"{link.ProviderName} {link.Kind}"
                : Limits.Clip(title);
            await _links.InsertOneAsync(link);
            return link;
        }

        public async Task RenameAsync(string id, string title)
        {
            var me = await _user.RequireIdAsync();
            if (string.IsNullOrWhiteSpace(title)) throw new LimitException(SharedResource.Get("Give it a name."));
            var link = await _links.Find(l => l.Id == id && l.OwnerId == me).FirstOrDefaultAsync();
            if (link is null) return;
            link.Title = Limits.Clip(title);
            await _links.ReplaceOneAsync(l => l.Id == id && l.OwnerId == me, link);
            Changed?.Invoke();
        }

        public async Task DeleteAsync(string id)
        {
            var me = await _user.RequireIdAsync();
            await _links.DeleteOneAsync(l => l.Id == id && l.OwnerId == me);
            Changed?.Invoke();
        }

        // Loads a link into the music bar (the player starts when the user presses play in it).
        public async Task PlayAsync(string id)
        {
            var me = await _user.RequireIdAsync();
            if (!ObjectId.TryParse(id, out _)) return;
            foreach (var link in await _links.Find(l => l.OwnerId == me && (l.IsCurrent || l.Id == id)).ToListAsync())
            {
                link.IsCurrent = link.Id == id;
                await _links.ReplaceOneAsync(l => l.Id == link.Id && l.OwnerId == me, link);
            }
            Changed?.Invoke();
        }

        // Closes the music bar, which stops the music.
        public async Task StopAsync()
        {
            var me = await _user.RequireIdAsync();
            foreach (var link in await _links.Find(l => l.OwnerId == me && l.IsCurrent).ToListAsync())
            {
                link.IsCurrent = false;
                await _links.ReplaceOneAsync(l => l.Id == link.Id && l.OwnerId == me, link);
            }
            Changed?.Invoke();
        }
    }
}
