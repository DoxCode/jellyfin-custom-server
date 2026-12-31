using System;
using System.IO;
using System.Text.Json;
using Jellyfin.Api.Doxflix;
using Jellyfin.Extensions.Json;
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
    public void Read_UsesCompatibleDefaultsForOldSettings()
    {
        const string Legacy = """{"Style":{"Profile":"Theme"},"Entries":[{"Media":"YouTube"}]}""";
        var config = JsonSerializer.Deserialize<SliderConfiguration>(Legacy, JsonDefaults.Options);
        Assert.NotNull(config);
        Assert.Equal("Panoramic", config.Style.Layout);
        Assert.True(config.Style.ShowThumbnails);
        Assert.True(config.Style.ShowCarouselProgress);
        Assert.Equal("Auto", config.VideoLayout);
        var entry = Assert.Single(config.Entries);
        Assert.Equal("Inherit", entry.VideoLayout);
        Assert.Equal("Inherit", entry.VideoAutoplay);
        Assert.Equal(0, entry.StartSeconds);
        Assert.Null(entry.EndSeconds);
        Assert.Equal(0, config.Style.Solid);
        Assert.Null(config.Style.BottomDarkness);
        Assert.Equal("Cover", config.Style.VideoFrame.Fit);
        Assert.Null(config.Style.VideoFrame.X);
        Assert.Null(entry.VideoFrame);
        Assert.Null(entry.Shading);
    }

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
            slide.VideoLayout = "Full";
            slide.VideoAutoplay = "On";
            slide.VideoFrame = new SliderVideoFrame { Zoom = 165, X = 18, Y = 77 };
            slide.MobileVideoFrame = new SliderVideoFrame { Fit = "Contain" };
            slide.Shading = new SliderShading { GradientSide = "Right", Solid = 48, BottomShadow = false };
            slide.StartSeconds = 15;
            slide.EndSeconds = 45;
            var config = new SliderConfiguration { Enabled = true, Entries = [slide, slide], VideoLayout = "Inset" };
            config.Style.Layout = "Cinematic";
            config.Style.ShowThumbnails = false;
            config.Style.ShowCarouselProgress = false;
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
            Assert.Equal("Cinematic", restored.Style.Layout);
            Assert.False(restored.Style.ShowThumbnails);
            Assert.False(restored.Style.ShowCarouselProgress);
            Assert.Equal("Inset", restored.VideoLayout);
            Assert.Equal("Full", restored.Entries[0].VideoLayout);
            Assert.Equal("On", restored.Entries[0].VideoAutoplay);
            Assert.Equal(165, restored.Entries[0].VideoFrame?.Zoom);
            Assert.Equal(18, restored.Entries[0].VideoFrame?.X);
            Assert.Equal(77, restored.Entries[0].VideoFrame?.Y);
            Assert.Equal("Contain", restored.Entries[0].MobileVideoFrame?.Fit);
            Assert.Equal("Right", restored.Entries[0].Shading?.GradientSide);
            Assert.Equal(48, restored.Entries[0].Shading?.Solid);
            Assert.False(restored.Entries[0].Shading?.BottomShadow);
            Assert.Equal(15, restored.Entries[0].StartSeconds);
            Assert.Equal(45, restored.Entries[0].EndSeconds);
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
