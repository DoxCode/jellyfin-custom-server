using System;

namespace MediaBrowser.Controller.Subtitles;

/// <summary>Schedules subtitle extraction without blocking library scans.</summary>
public interface ISubtitleExtractionScheduler
{
    /// <summary>Queues a newly probed video unless it is already pending or running.</summary>
    /// <param name="itemId">The identifier of the imported video.</param>
    void Enqueue(Guid itemId);
}
