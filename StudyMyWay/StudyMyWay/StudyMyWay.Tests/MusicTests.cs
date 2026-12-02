using StudyMyWay.Components.Model;
namespace StudyMyWay.Tests
{
    [TestClass]
    public sealed class MusicTests
    {
        private static string? EmbedFor(string link) => MusicLink.Parse(link, out _)?.EmbedUrl;

        [TestMethod]
        public void SpotifyPlaylistLinkWorks()
        {
            Assert.AreEqual("https://open.spotify.com/embed/playlist/37i9dQZF1DX8NTLI2TtZa6?utm_source=generator",
                EmbedFor("https://open.spotify.com/playlist/37i9dQZF1DX8NTLI2TtZa6"));
        }

        [TestMethod]
        public void SpotifyShareLinkWithCodeWorks()
        {
            Assert.AreEqual("https://open.spotify.com/embed/track/0Lr4kGOYn9l83EjuK6cZFQ?utm_source=generator",
                EmbedFor("https://open.spotify.com/track/0Lr4kGOYn9l83EjuK6cZFQ?si=abc123"));
        }

        [TestMethod]
        public void SpotifyLinkFromAnotherCountryWorks()
        {
            Assert.AreEqual("https://open.spotify.com/embed/album/4aawyAB9vmqN3uQ7FjRGTy?utm_source=generator",
                EmbedFor("https://open.spotify.com/intl-es/album/4aawyAB9vmqN3uQ7FjRGTy"));
        }

        [TestMethod]
        public void SpotifyAppLinkWorks()
        {
            Assert.AreEqual("https://open.spotify.com/embed/playlist/37i9dQZF1DX8NTLI2TtZa6?utm_source=generator",
                EmbedFor("spotify:playlist:37i9dQZF1DX8NTLI2TtZa6"));
        }

        [TestMethod]
        public void SpotifySongIsCalledASong()
        {
            Assert.AreEqual("song", MusicLink.Parse("https://open.spotify.com/track/0Lr4kGOYn9l83EjuK6cZFQ", out _)!.Kind);
        }

        [TestMethod]
        public void AppleMusicAlbumLinkWorks()
        {
            Assert.AreEqual("https://embed.music.apple.com/us/album/1989-taylors-version/1708308989",
                EmbedFor("https://music.apple.com/us/album/1989-taylors-version/1708308989"));
        }

        [TestMethod]
        public void AppleMusicSongInsideAnAlbumKeepsTheSong()
        {
            Assert.AreEqual("https://embed.music.apple.com/us/album/1989-taylors-version/1708308989?i=1708309002",
                EmbedFor("https://music.apple.com/us/album/1989-taylors-version/1708308989?i=1708309002"));
        }

        [TestMethod]
        public void AppleMusicPlaylistLinkWorks()
        {
            Assert.AreEqual("https://embed.music.apple.com/us/playlist/study-beats/pl.u-8aAVZAoFGyDx",
                EmbedFor("https://music.apple.com/us/playlist/study-beats/pl.u-8aAVZAoFGyDx"));
        }

        [TestMethod]
        public void AudiomackSongLinkWorks()
        {
            Assert.AreEqual("https://audiomack.com/embed/song/innercatmusic/allegro-in-b-flat-k-3",
                EmbedFor("https://audiomack.com/innercatmusic/song/allegro-in-b-flat-k-3"));
        }

        [TestMethod]
        public void OlderAudiomackLinkWorks()
        {
            Assert.AreEqual("https://audiomack.com/embed/song/innercatmusic/allegro-in-b-flat-k-3",
                EmbedFor("https://audiomack.com/song/innercatmusic/allegro-in-b-flat-k-3"));
        }

        [TestMethod]
        public void AudiomackPlaylistLinkWorks()
        {
            Assert.AreEqual("https://audiomack.com/embed/playlist/someone/study-mix",
                EmbedFor("https://audiomack.com/someone/playlist/study-mix"));
        }

        [TestMethod]
        public void YouTubeLinkIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://www.youtube.com/watch?v=jfKfPfyJRdk"));
        }

        [TestMethod]
        public void LookAlikeSiteIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://open.spotify.com.evil.example/playlist/37i9dQZF1DX8NTLI2TtZa6"));
        }

        [TestMethod]
        public void ScriptLinkIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("javascript:alert(1)"));
        }

        [TestMethod]
        public void SpotifyLinkWithBadIdIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://open.spotify.com/playlist/../../evil"));
        }

        [TestMethod]
        public void EmptyLinkGivesAMessage()
        {
            MusicLink.Parse("", out var error);
            Assert.IsNotNull(error);
        }

        [TestMethod]
        public void SpotifyPlayerIsCompact()
        {
            var link = MusicLink.Parse("https://open.spotify.com/playlist/37i9dQZF1DX8NTLI2TtZa6", out _)!;
            Assert.AreEqual(152, link.PlayerHeight);
        }
    }
}
