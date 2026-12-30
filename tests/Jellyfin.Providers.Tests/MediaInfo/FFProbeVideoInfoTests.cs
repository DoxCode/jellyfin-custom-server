using System;
using System.Collections.Generic;
using System.Threading;
using AutoFixture;
using AutoFixture.AutoMoq;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Subtitles;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using MediaBrowser.Providers.MediaInfo;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.MediaInfo;

public class FFProbeVideoInfoTests
{
    private readonly FFProbeVideoInfo _fFProbeVideoInfo;
    private readonly DoxflixOptions _options = new();
    private readonly Mock<IMediaStreamRepository> _streams = new();
    private readonly Mock<ISubtitleExtractionScheduler> _scheduler = new();
    private readonly Mock<IMediaSourceManager> _sources = new();

    public FFProbeVideoInfoTests()
    {
        var serverConfiguration = new ServerConfiguration()
        {
            DummyChapterDuration = (int)TimeSpan.FromMinutes(5).TotalSeconds
        };
        var serverConfig = new Mock<IServerConfigurationManager>();
        serverConfig.Setup(c => c.Configuration)
            .Returns(serverConfiguration);
        serverConfig.Setup(c => c.GetConfiguration(DoxflixOptions.Key)).Returns(_options);

        IFixture fixture = new Fixture().Customize(new AutoMoqCustomization { ConfigureMembers = true });
        fixture.Inject(serverConfig);
        fixture.Inject(_streams.Object);
        fixture.Inject(_scheduler.Object);
        fixture.Inject(_sources.Object);
        _fFProbeVideoInfo = fixture.Create<FFProbeVideoInfo>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveMediaStreams_QueuesOnlyAfterFirstVideoIsSaved(bool movie)
    {
        _options.EnableSubtitleExtractionOnImport = true;
        Video video = movie ? new Movie() : new Episode();
        video.Id = Guid.NewGuid();
        video.Path = "/library/video.mkv";
        video.HasSubtitles = true;
        video.DefaultVideoStreamIndex = 0;
        _sources.Setup(s => s.GetPathProtocol(video.Path)).Returns(MediaProtocol.File);
        var track = new MediaStream { Type = MediaStreamType.Video };
        MediaStream[] streams = [track, new MediaStream { Type = MediaStreamType.Subtitle, Index = 1 }];
        var saved = false;
        _streams.Setup(r => r.GetMediaStreams(It.Is<MediaStreamQuery>(q => q.ItemId.Equals(video.Id) && q.Type == MediaStreamType.Video)))
            .Returns(() => saved ? [track] : Array.Empty<MediaStream>());
        _streams.Setup(r => r.SaveMediaStreams(video.Id, streams, It.IsAny<CancellationToken>())).Callback(() => saved = true);
        _scheduler.Setup(s => s.Enqueue(video.Id)).Callback(() => Assert.True(saved));

        _fFProbeVideoInfo.SaveMediaStreams(video, streams, TestContext.Current.CancellationToken);
        _fFProbeVideoInfo.SaveMediaStreams(video, streams, TestContext.Current.CancellationToken);

        _scheduler.Verify(s => s.Enqueue(video.Id), Times.Once);
        _streams.Verify(r => r.SaveMediaStreams(video.Id, streams, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Theory]
    [InlineData(false, true, MediaProtocol.File)]
    [InlineData(true, false, MediaProtocol.File)]
    [InlineData(true, true, MediaProtocol.Http)]
    public void SaveMediaStreams_SkipsIneligibleImports(bool enabled, bool subtitles, MediaProtocol protocol)
    {
        _options.EnableSubtitleExtractionOnImport = enabled;
        var movie = new Movie { Id = Guid.NewGuid(), Path = "/movie.mkv", HasSubtitles = subtitles, DefaultVideoStreamIndex = 0 };
        _sources.Setup(s => s.GetPathProtocol(movie.Path)).Returns(protocol);
        _fFProbeVideoInfo.SaveMediaStreams(movie, [], TestContext.Current.CancellationToken);

        _scheduler.Verify(s => s.Enqueue(It.IsAny<Guid>()), Times.Never);
        _streams.Verify(r => r.GetMediaStreams(It.IsAny<MediaStreamQuery>()), Times.Never);
        _streams.Verify(r => r.SaveMediaStreams(movie.Id, It.IsAny<IReadOnlyList<MediaStream>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void CreateDummyChapters_InvalidRuntime_ThrowsArgumentException(long? runtime)
    {
        Assert.Throws<ArgumentException>(
            () => _fFProbeVideoInfo.CreateDummyChapters(new Video()
            {
                RunTimeTicks = runtime
            }));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(0L, 0)]
    [InlineData(1L, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 3, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 5, 1)]
    [InlineData((TimeSpan.TicksPerMinute * 5) + 1, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 50, 10)]
    public void CreateDummyChapters_ValidRuntime_CorrectChaptersCount(long? runtime, int chaptersCount)
    {
        var chapters = _fFProbeVideoInfo.CreateDummyChapters(new Video()
        {
            RunTimeTicks = runtime
        });

        Assert.Equal(chaptersCount, chapters.Length);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(TimeSpan.TicksPerMinute * 3)]
    [InlineData(TimeSpan.TicksPerMinute * 5)]
    [InlineData((TimeSpan.TicksPerMinute * 5) + 1)]
    [InlineData((TimeSpan.TicksPerMinute * 50) + 1)]
    public void CreateDummyChapters_PositiveRuntime_NoChapterBeyondRuntime(long runtime)
    {
        var chapters = _fFProbeVideoInfo.CreateDummyChapters(new Video()
        {
            RunTimeTicks = runtime
        });

        Assert.All(chapters, chapter => Assert.True(chapter.StartPositionTicks < runtime));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FetchEmbeddedInfo_NoExtra_AppliesContainerDates(bool replaceAllMetadata)
    {
        var video = new Video();

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(replaceAllMetadata), new LibraryOptions());

        Assert.Equal(2016, video.ProductionYear);
        Assert.Equal(new DateTime(2016, 5, 4, 0, 0, 0, DateTimeKind.Utc), video.PremiereDate);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FetchEmbeddedInfo_Extra_IgnoresContainerDates(bool replaceAllMetadata)
    {
        var video = new Video
        {
            ExtraType = ExtraType.Trailer,
            ProductionYear = 1982,
            PremiereDate = new DateTime(1982, 6, 25, 0, 0, 0, DateTimeKind.Utc)
        };

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(replaceAllMetadata), new LibraryOptions());

        Assert.Equal(1982, video.ProductionYear);
        Assert.Equal(new DateTime(1982, 6, 25, 0, 0, 0, DateTimeKind.Utc), video.PremiereDate);
    }

    [Fact]
    public void FetchEmbeddedInfo_ExtraWithoutDates_StaysWithoutDates()
    {
        var video = new Video
        {
            ExtraType = ExtraType.Trailer
        };

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(false), new LibraryOptions());

        Assert.Null(video.ProductionYear);
        Assert.Null(video.PremiereDate);
    }

    private static MediaBrowser.Model.MediaInfo.MediaInfo CreateMediaInfoWithDates()
        => new()
        {
            ProductionYear = 2016,
            PremiereDate = new DateTime(2016, 5, 4, 0, 0, 0, DateTimeKind.Utc)
        };

    private static MetadataRefreshOptions CreateRefreshOptions(bool replaceAllMetadata)
        => new(Mock.Of<IDirectoryService>())
        {
            ReplaceAllMetadata = replaceAllMetadata
        };
}
