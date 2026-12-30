using System;
using System.IO;
using Jellyfin.Api.Doxflix;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Api.Tests.Doxflix;

public sealed class SliderStoreTests
{
    [Fact]
    public void Publish_ProtectsSharedAssetsUntilLastReferenceAndSurvivesRestart()
    {
        var temp = Directory.CreateTempSubdirectory();
        try
        {
            var configuration = new Mock<IServerConfigurationManager>();
            configuration.Setup(c => c.ApplicationPaths.DataPath).Returns(temp.FullName);
            var library = new Mock<ILibraryManager>();
            var id = Guid.NewGuid();
            library.Setup(l => l.GetItemById<BaseItem>(id)).Returns(new Movie { Id = id });
            using var store = new SliderStore(configuration.Object, library.Object, NullLogger<SliderStore>.Instance);
            var asset = $"{Guid.NewGuid():N}.mp4";
            var staged = store.Temporary(asset);
            Directory.CreateDirectory(Path.GetDirectoryName(staged)!);
            File.WriteAllText(staged, "test");
            var slide = new SliderEntry { ItemId = id, Media = "Upload", Trailer = asset, Badges = [new SliderBadge { Text = "4K" }] };
            var config = new SliderConfiguration { Enabled = true, Entries = [slide, slide] };
            Assert.True(store.Publish(config));
            Assert.False(File.Exists(staged));
            var path = store.Find(asset, null, true);
            Assert.True(File.Exists(path));
            Assert.Null(store.Find(asset, null, false));
            Assert.False(store.Publish(new SliderConfiguration()));
            Assert.True(File.Exists(path));

            using var restarted = new SliderStore(configuration.Object, library.Object, NullLogger<SliderStore>.Instance);
            var restored = restarted.Read();
            Assert.Equal(2, restored.Entries.Count);
            Assert.Equal("4K", Assert.Single(restored.Entries[0].Badges).Text);
            restored.Enabled = false;
            restored.Entries = [slide];
            Assert.True(restarted.Publish(restored));
            restarted.Discard(asset);
            Assert.True(File.Exists(path));
            slide.Trailer = $"{Guid.NewGuid():N}.mp4";
            Assert.Throws<ArgumentException>(() => restarted.Publish(restored));
            Assert.True(File.Exists(path));
            restored.Entries = [];
            Assert.True(restarted.Publish(restored));
            Assert.False(File.Exists(path));
        }
        finally
        {
            temp.Delete(true);
        }
    }
}
