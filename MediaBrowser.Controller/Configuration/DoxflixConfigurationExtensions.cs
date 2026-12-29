using MediaBrowser.Common.Configuration;

namespace MediaBrowser.Controller.Configuration;

/// <summary>Access to the active settings. A save replaces the configuration instance.</summary>
public static class DoxflixConfigurationExtensions
{
    /// <summary>Reads the current settings.</summary>
    /// <param name="manager">The server configuration manager.</param>
    /// <returns>The current Doxflix settings.</returns>
    public static DoxflixOptions GetDoxflix(this IConfigurationManager manager)
        => manager.GetConfiguration<DoxflixOptions>(DoxflixOptions.Key) ?? new DoxflixOptions();
}
