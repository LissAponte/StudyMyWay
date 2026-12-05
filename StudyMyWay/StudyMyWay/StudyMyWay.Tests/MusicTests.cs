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

        [TestMethod]
        public void MissingLinkGivesAMessage()
        {
            MusicLink.Parse(null, out var error);
            Assert.AreEqual("Paste a link from Spotify, Apple Music, Audiomack or YouTube Music.", error);
        }

        [TestMethod]
        public void VeryLongLinkIsNotAllowed()
        {
            var link = MusicLink.Parse("https://open.spotify.com/playlist/" + new string('a', MusicLink.MaxUrlLength), out var error);
            Assert.IsNull(link);
            Assert.AreEqual("That link is too long.", error);
        }

        [TestMethod]
        public void SpotifySettingsPageIsNotMusic()
        {
            MusicLink.Parse("https://open.spotify.com/settings", out var error);
            Assert.AreEqual("That Spotify link isn't a song, album, playlist, artist or podcast.", error);
        }

        [TestMethod]
        public void PlainTextIsNotALink()
        {
            Assert.IsNull(MusicLink.Parse("lo-fi beats", out var error));
            Assert.IsNotNull(error);
        }

        [TestMethod]
        public void LinkWithSpacesAroundItWorks()
        {
            Assert.IsNotNull(MusicLink.Parse("   https://open.spotify.com/playlist/37i9dQZF1DX8NTLI2TtZa6   ", out _));
        }

        [TestMethod]
        public void AppleMusicLinkIsAppleMusic()
        {
            var link = MusicLink.Parse("https://music.apple.com/us/album/1989-taylors-version/1708308989", out _)!;
            Assert.AreEqual(MusicProvider.AppleMusic, link.Provider);
            Assert.AreEqual("Apple Music", link.ProviderName);
        }

        [TestMethod]
        public void AppleMusicPlayerHeight()
        {
            Assert.AreEqual(175, new MusicLink { Provider = MusicProvider.AppleMusic }.PlayerHeight);
        }

        [TestMethod]
        public void AudiomackPlayerIsTallest()
        {
            Assert.AreEqual(252, new MusicLink { Provider = MusicProvider.Audiomack }.PlayerHeight);
        }

        [TestMethod]
        public void PastedLinkIsKeptForOpeningInTheApp()
        {
            var pasted = "https://audiomack.com/innercatmusic/song/allegro-in-b-flat-k-3";
            Assert.AreEqual(pasted, MusicLink.Parse(pasted, out _)!.Url);
        }

        // ---------- YouTube Music ----------

        [TestMethod]
        public void YouTubeMusicSongLinkWorks()
        {
            var link = MusicLink.Parse("https://music.youtube.com/watch?v=jfKfPfyJRdk&si=abc123", out _)!;
            Assert.AreEqual(MusicProvider.YouTubeMusic, link.Provider);
            Assert.AreEqual("YouTube Music", link.ProviderName);
            Assert.AreEqual("song", link.Kind);
            Assert.AreEqual("https://www.youtube-nocookie.com/embed/jfKfPfyJRdk", link.EmbedUrl);
        }

        [TestMethod]
        public void YouTubeMusicSongInPlaylistKeepsThePlaylist()
        {
            Assert.AreEqual("https://www.youtube-nocookie.com/embed/jfKfPfyJRdk?list=PL4fGSI1pDJn6puJdseH2Rt9sMvt9E2M4i",
                EmbedFor("https://music.youtube.com/watch?v=jfKfPfyJRdk&list=PL4fGSI1pDJn6puJdseH2Rt9sMvt9E2M4i"));
        }

        [TestMethod]
        public void YouTubeMusicPlaylistLinkWorks()
        {
            var link = MusicLink.Parse("https://music.youtube.com/playlist?list=PL4fGSI1pDJn6puJdseH2Rt9sMvt9E2M4i&si=xyz", out _)!;
            Assert.AreEqual("playlist", link.Kind);
            Assert.AreEqual("https://www.youtube-nocookie.com/embed/videoseries?list=PL4fGSI1pDJn6puJdseH2Rt9sMvt9E2M4i", link.EmbedUrl);
        }

        [TestMethod]
        public void YouTubeMusicAlbumIsCalledAnAlbum()
        {
            var link = MusicLink.Parse("https://music.youtube.com/playlist?list=OLAK5uy_kXg5Hbe8mX3w9Vr2u5bbsP9qJSvhSHqfk", out _)!;
            Assert.AreEqual("album", link.Kind);
        }

        [TestMethod]
        public void YouTubeMusicMixIsNotAllowed()
        {
            Assert.IsNull(MusicLink.Parse("https://music.youtube.com/playlist?list=RDCLAK5uy_kmPRjHDECIcuVwnKsx2Ng7fyNgFKWNJFs", out var error));
            StringAssert.Contains(error, "mixes");
        }

        [TestMethod]
        public void YouTubeMusicSongFromAMixStillPlaysTheSong()
        {
            Assert.AreEqual("https://www.youtube-nocookie.com/embed/jfKfPfyJRdk",
                EmbedFor("https://music.youtube.com/watch?v=jfKfPfyJRdk&list=RDAMVMjfKfPfyJRdk"));
        }

        [TestMethod]
        public void YouTubeMusicLinkWithBadIdIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://music.youtube.com/watch?v=short"));
        }

        [TestMethod]
        public void YouTubeMusicIdCannotSneakInOtherCode()
        {
            Assert.IsNull(EmbedFor("https://music.youtube.com/watch?v=abc\"><script>"));
            Assert.IsNull(EmbedFor("https://music.youtube.com/playlist?list=PL1234567890\"onload=alert(1)"));
        }

        [TestMethod]
        public void YouTubeMusicBrowsePageIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://music.youtube.com/browse/MPREb_abcdefghijk"));
        }

        [TestMethod]
        public void YouTubeMusicLookAlikeSiteIsNotAllowed()
        {
            Assert.IsNull(EmbedFor("https://music.youtube.com.evil.example/watch?v=jfKfPfyJRdk"));
        }

        [TestMethod]
        public void YouTubeMusicPlayerFitsTheMusicBar()
        {
            Assert.AreEqual(198, new MusicLink { Provider = MusicProvider.YouTubeMusic }.PlayerHeight);
        }
    }
}
