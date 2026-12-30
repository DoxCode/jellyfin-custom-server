using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Common.Extensions;
using MediaBrowser.Controller.Subtitles;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Configuration;

/// <summary>Server-wide settings for Doxflix.</summary>
public sealed class DoxflixOptions
{
    /// <summary>The named configuration key.</summary>
    public const string Key = "doxflix";

    /// <summary>Gets or sets a value indicating whether to extract subtitles when importing movies and episodes.</summary>
    public bool EnableSubtitleExtractionOnImport { get; set; }

    /// <summary>Gets or sets a value indicating whether to restrict subtitle playback and extraction.</summary>
    public bool EnableSubtitleLanguageFilter { get; set; }

    /// <summary>Gets or sets the allowed language tags.</summary>
    public string[] SubtitleExtractionLanguages { get; set; } = [];

    /// <summary>Checks an individual subtitle, including external files and cached tracks.</summary>
    /// <param name="stream">The subtitle track.</param>
    /// <returns>Whether the track is allowed.</returns>
    public bool AllowsSubtitle(MediaStream stream)
        => !EnableSubtitleLanguageFilter || SubtitleLanguages.Matches(SubtitleExtractionLanguages, stream.Language, stream.Title, stream.LocalizedLanguage);

    /// <summary>Filters the library language list, which has no individual track titles.</summary>
    /// <param name="language">Language reported by the library.</param>
    /// <returns>Whether the language is allowed.</returns>
    public bool AllowsLanguage(string language)
        => !EnableSubtitleLanguageFilter || SubtitleLanguages.Matches(SubtitleExtractionLanguages, language, null, null);

    /// <summary>Rejects excluded subtitles before reading files or starting FFmpeg.</summary>
    /// <param name="stream">The requested subtitle track.</param>
    public void RequireSubtitle(MediaStream stream)
    {
        if (!AllowsSubtitle(stream))
        {
            throw new ResourceNotFoundException("Subtitle track not found.");
        }
    }

    /// <summary>Filters the playback view without renumbering streams or changing FFmpeg's input list.</summary>
    /// <param name="streams">All source streams in their original order.</param>
    /// <returns>The streams available for selection.</returns>
    public IReadOnlyList<MediaStream> VisibleStreams(IReadOnlyList<MediaStream> streams)
        => EnableSubtitleLanguageFilter
            ? streams.Where(s => s.Type != MediaStreamType.Subtitle || AllowsSubtitle(s)).ToArray()
            : streams;

    /// <summary>Returns a presentation copy only when filtering is enabled.</summary>
    /// <param name="source">The original media source.</param>
    /// <returns>The media source to present to the client.</returns>
    public MediaSourceInfo ForPlayback(MediaSourceInfo source)
    {
        if (!EnableSubtitleLanguageFilter)
        {
            return source;
        }

        return source.WithMediaStreams(VisibleStreams(source.MediaStreams));
    }
}
