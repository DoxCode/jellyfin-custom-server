using System;
using System.Linq;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Configuration;

namespace MediaBrowser.MediaEncoding.Configuration;

/// <summary>Stores the filter independently of transcoding settings.</summary>
internal sealed class DoxflixConfigurationStore : ConfigurationStore, IValidatingConfiguration
{
    /// <summary>Initializes a new instance of the <see cref="DoxflixConfigurationStore"/> class.</summary>
    public DoxflixConfigurationStore()
    {
        Key = DoxflixOptions.Key;
        ConfigurationType = typeof(DoxflixOptions);
    }

    /// <inheritdoc />
    public void Validate(object oldConfig, object newConfig)
    {
        var options = (DoxflixOptions)newConfig;
        if (options.SubtitleExtractionLanguages is null
            || options.SubtitleExtractionLanguages.Any(string.IsNullOrWhiteSpace)
            || (options.EnableSubtitleLanguageFilter && options.SubtitleExtractionLanguages.Length == 0))
        {
            throw new ArgumentException("Select at least one subtitle language when the filter is enabled.", nameof(newConfig));
        }
    }
}
