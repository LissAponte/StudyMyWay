using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudyMyWay.Components.Model
{
    public enum MusicProvider { Spotify, AppleMusic, Audiomack }

    // A playlist, album or song link a user saved for background music.
    // Stored in the "MusicLinks" collection. The music bar plays it with the provider's own player.
    [BsonIgnoreExtraElements]
    public class MusicLink
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

        // The account this belongs to (AppUser.Id). Each user only ever sees their own.
        public string? OwnerId { get; set; }

        public string Title { get; set; } = "";

        // The link the user pasted, kept so they can open it in the provider's app.
        public string Url { get; set; } = "";

        public MusicProvider Provider { get; set; }

        // "playlist", "album", "song"...
        public string Kind { get; set; } = "";

        // The provider's official player address, always built by Parse (never the pasted text).
        public string EmbedUrl { get; set; } = "";

        // The one currently loaded in the music bar.
        public bool IsCurrent { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string ProviderName => ProviderNames[Provider];

        // Player height in pixels (each provider's compact player).
        public int PlayerHeight => Provider switch
        {
            MusicProvider.Spotify => 152,
            MusicProvider.AppleMusic => 175,
            _ => 252,
        };

        public static readonly IReadOnlyDictionary<MusicProvider, string> ProviderNames = new Dictionary<MusicProvider, string>
        {
            [MusicProvider.Spotify] = "Spotify",
            [MusicProvider.AppleMusic] = "Apple Music",
            [MusicProvider.Audiomack] = "Audiomack",
        };

        public const int MaxUrlLength = 300;
        public const int MaxPerUser = 30;

        private static readonly Regex SpotifyPath = new(
            @"^/(?:intl-[a-z]{2}(?:-[a-z]{2})?/)?(track|album|playlist|artist|episode|show)/([A-Za-z0-9]{22})/?$",
            RegexOptions.IgnoreCase);
        private static readonly Regex SpotifyUri = new(
            @"^spotify:(track|album|playlist|artist|episode|show):([A-Za-z0-9]{22})$", RegexOptions.IgnoreCase);
        private static readonly Regex ApplePath = new(
            @"^/([a-z]{2})/(album|playlist|song)/(?:([A-Za-z0-9%._~-]+)/)?(\d+|pl\.[A-Za-z0-9-]+)/?$",
            RegexOptions.IgnoreCase);
        private static readonly Regex AudiomackPath = new(
            @"^/(?:([A-Za-z0-9._-]+)/(song|album|playlist)|(song|album|playlist)/([A-Za-z0-9._-]+))/([A-Za-z0-9._-]+)/?$",
            RegexOptions.IgnoreCase);
        private static readonly Regex AppleSongInAlbum = new(@"(?:^|&)i=(\d+)(?:&|$)");

        // Turns a pasted share link into the provider's official player address.
        // Returns null with a message for the user when the link isn't one we can play.
        // Only these three providers' own addresses are ever put in the page.
        public static MusicLink? Parse(string? pasted, out string? error)
        {
            error = null;
            var text = pasted?.Trim() ?? "";
            if (text.Length == 0)
            {
                error = "Paste a link from Spotify, Apple Music or Audiomack.";
                return null;
            }
            if (text.Length > MaxUrlLength)
            {
                error = "That link is too long.";
                return null;
            }

            // Spotify app links like spotify:playlist:37i9dQZF1DX8NTLI2TtZa6
            var uri = SpotifyUri.Match(text);
            if (uri.Success)
                return Spotify(uri.Groups[1].Value, uri.Groups[2].Value, text);

            if (!Uri.TryCreate(text, UriKind.Absolute, out var url) || (url.Scheme != "https" && url.Scheme != "http"))
            {
                error = "That isn't a web link. In your music app, use Share → Copy link, then paste it here.";
                return null;
            }

            var host = url.Host.ToLowerInvariant();
            var path = url.AbsolutePath;

            if (host == "open.spotify.com")
            {
                var m = SpotifyPath.Match(path);
                if (m.Success) return Spotify(m.Groups[1].Value, m.Groups[2].Value, text);
                error = "That Spotify link isn't a song, album, playlist, artist or podcast.";
                return null;
            }

            if (host == "music.apple.com")
            {
                var m = ApplePath.Match(path);
                if (!m.Success)
                {
                    error = "That Apple Music link isn't a song, album or playlist.";
                    return null;
                }
                var country = m.Groups[1].Value.ToLowerInvariant();
                var kind = m.Groups[2].Value.ToLowerInvariant();
                var slug = m.Groups[3].Success ? m.Groups[3].Value + "/" : "";
                var id = m.Groups[4].Value;
                var song = AppleSongInAlbum.Match(url.Query.TrimStart('?'));
                var embed = $"https://embed.music.apple.com/{country}/{kind}/{slug}{id}" + (song.Success ? $"?i={song.Groups[1].Value}" : "");
                return new MusicLink
                {
                    Provider = MusicProvider.AppleMusic,
                    Kind = song.Success ? "song" : kind,
                    EmbedUrl = embed,
                    Url = text,
                };
            }

            if (host is "audiomack.com" or "www.audiomack.com")
            {
                var m = AudiomackPath.Match(path);
                if (!m.Success)
                {
                    error = "That Audiomack link isn't a song, album or playlist.";
                    return null;
                }
                // Both audiomack.com/artist/song/name and the older audiomack.com/song/artist/name work.
                var kind = (m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value).ToLowerInvariant();
                var artist = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[4].Value;
                var name = m.Groups[5].Value;
                return new MusicLink
                {
                    Provider = MusicProvider.Audiomack,
                    Kind = kind,
                    EmbedUrl = $"https://audiomack.com/embed/{kind}/{artist}/{name}",
                    Url = text,
                };
            }

            error = "Only Spotify, Apple Music and Audiomack links can be played here.";
            return null;
        }

        private static MusicLink Spotify(string kind, string id, string pasted)
        {
            kind = kind.ToLowerInvariant();
            return new MusicLink
            {
                Provider = MusicProvider.Spotify,
                Kind = kind == "track" ? "song" : kind == "show" ? "podcast" : kind,
                EmbedUrl = $"https://open.spotify.com/embed/{kind}/{id}?utm_source=generator",
                Url = pasted,
            };
        }
    }
}
