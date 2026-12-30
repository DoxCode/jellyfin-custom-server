using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Controller.Subtitles;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.MediaInfo;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Emby.Server.Implementations.EntryPoints;

/// <summary>Prepares the playback subtitle cache one imported video at a time.</summary>
public sealed class SubtitleExtractionService(
    IServerConfigurationManager configuration,
    ILibraryManager library,
    IMediaSourceManager sources,
    ISubtitleEncoder encoder,
    ILogger<SubtitleExtractionService> logger) : BackgroundService, ISubtitleExtractionScheduler
{
    private readonly ConcurrentDictionary<Guid, byte> _pending = new();
    private readonly Channel<Guid> _queue = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    /// <inheritdoc />
    public void Enqueue(Guid itemId)
    {
        if (_pending.TryAdd(itemId, 0))
        {
            _queue.Writer.TryWrite(itemId);
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var itemId in _queue.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            stoppingToken.ThrowIfCancellationRequested();
            try
            {
                if (!configuration.GetDoxflix().EnableSubtitleExtractionOnImport
                    || library.GetItemById(itemId) is not Video video)
                {
                    continue;
                }

                // Other versions may already be in the library. Only process the imported source.
                var source = sources.GetStaticMediaSources(video, enablePathSubstitution: false)
                    .FirstOrDefault(s => Guid.TryParse(s.Id, out var id) && id.Equals(itemId));
                if (source is { Protocol: MediaProtocol.File, IsRemote: false, Type: not MediaSourceType.Placeholder }
                    && !string.IsNullOrEmpty(source.Path))
                {
                    await encoder.ExtractAllExtractableSubtitles(source, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Unable to prepare subtitles for imported video {ItemId}", itemId);
            }
            finally
            {
                _pending.TryRemove(itemId, out _);
            }
        }
    }
}
