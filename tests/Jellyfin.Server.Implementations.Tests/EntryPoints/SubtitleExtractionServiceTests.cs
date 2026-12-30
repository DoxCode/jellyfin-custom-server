using System;
using System.Threading;
using System.Threading.Tasks;
using Emby.Server.Implementations.EntryPoints;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.MediaInfo;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.EntryPoints;

public class SubtitleExtractionServiceTests
{
    [Fact]
    public async Task Enqueue_ProcessesOnlyImportedSourceOnceAndContinuesAfterFailure()
    {
        var token = TestContext.Current.CancellationToken;
        var config = new Mock<IServerConfigurationManager>();
        var options = new DoxflixOptions { EnableSubtitleExtractionOnImport = true };
        config.Setup(c => c.GetConfiguration(DoxflixOptions.Key)).Returns(() => options);
        var library = new Mock<ILibraryManager>();
        var sources = new Mock<IMediaSourceManager>();
        var encoder = new Mock<ISubtitleEncoder>();
        var first = new Movie { Id = Guid.NewGuid() };
        var second = new Movie { Id = Guid.NewGuid() };
        var firstSource = new MediaSourceInfo { Id = first.Id.ToString("N"), Path = "/first.mkv", Protocol = MediaProtocol.File };
        var secondSource = new MediaSourceInfo { Id = second.Id.ToString("N"), Path = "/second.mkv", Protocol = MediaProtocol.File };
        library.Setup(m => m.GetItemById(first.Id)).Returns(first);
        library.Setup(m => m.GetItemById(second.Id)).Returns(second);
        sources.Setup(m => m.GetStaticMediaSources(first, false, null)).Returns([secondSource, firstSource]);
        sources.Setup(m => m.GetStaticMediaSources(second, false, null)).Returns([firstSource, secondSource]);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        encoder.Setup(e => e.ExtractAllExtractableSubtitles(firstSource, It.IsAny<CancellationToken>()))
            .Returns((MediaSourceInfo _, CancellationToken ct) =>
            {
                started.TrySetResult();
                return release.Task.WaitAsync(ct);
            });
        encoder.Setup(e => e.ExtractAllExtractableSubtitles(secondSource, It.IsAny<CancellationToken>()))
            .Callback(() => finished.TrySetResult()).Returns(Task.CompletedTask);
        using var service = new SubtitleExtractionService(config.Object, library.Object, sources.Object, encoder.Object, NullLogger<SubtitleExtractionService>.Instance);
        service.Enqueue(first.Id);
        service.Enqueue(first.Id);
        await service.StartAsync(token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        service.Enqueue(first.Id);
        service.Enqueue(second.Id);
        Assert.False(finished.Task.IsCompleted);
        release.SetException(new InvalidOperationException("Failed extraction"));
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        await service.StopAsync(token);

        encoder.Verify(e => e.ExtractAllExtractableSubtitles(firstSource, It.IsAny<CancellationToken>()), Times.Once);
        encoder.Verify(e => e.ExtractAllExtractableSubtitles(secondSource, It.IsAny<CancellationToken>()), Times.Once);
    }
}
