using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Extensions.Json;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Library;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Api.Doxflix;

/// <summary>Publishes an atomic snapshot and owns only files inside the slider directory.</summary>
public sealed partial class SliderStore(
    IServerConfigurationManager configuration,
    ILibraryManager library,
    ILogger<SliderStore> logger) : BackgroundService
{
    private readonly Lock _gate = new();
    private readonly string _root = Path.Combine(configuration.ApplicationPaths.DataPath, "doxflix", "slider");

    private string Manifest => Path.Combine(_root, "configuration.json");

    /// <summary>Read a new independent copy before filtering for the caller.</summary>
    /// <returns>The published configuration.</returns>
    public SliderConfiguration Read()
    {
        lock (_gate)
        {
            return File.Exists(Manifest)
                ? JsonSerializer.Deserialize<SliderConfiguration>(File.ReadAllBytes(Manifest), JsonDefaults.Options) ?? throw new InvalidDataException()
                : new SliderConfiguration { Style = { Solid = 20, BottomDarkness = 76 } };
        }
    }

    /// <summary>Get the enabled slides visible to a specific user.</summary>
    /// <param name="user">Signed in viewer.</param>
    /// <returns>The filtered configuration.</returns>
    public SliderConfiguration ForUser(User user)
    {
        var config = Read();
        config.Entries = config.Enabled
            ? config.Entries.Where(entry => Visible(entry, user)).ToArray()
            : [];
        return config;
    }

    /// <summary>Validate all references and publish a new revision.</summary>
    /// <param name="next">Proposed snapshot.</param>
    /// <returns>False for a stale revision.</returns>
    public bool Publish(SliderConfiguration next)
    {
        foreach (var entry in next.Entries)
        {
            if (entry is null || entry.Badges.Any(b => b is null))
            {
                throw new ArgumentException("Invalid slide.", nameof(next));
            }

            var item = library.GetItemById<BaseItem>(entry.ItemId);
            if (item is not (Movie or Series) || !ValidSource(entry, item, null))
            {
                throw new ArgumentException("Invalid movie, series or trailer.", nameof(next));
            }
        }

        lock (_gate)
        {
            var current = Read();
            if (next.Revision != current.Revision)
            {
                return false;
            }

            var previous = current.Entries.SelectMany(Assets).ToHashSet(StringComparer.Ordinal);
            var active = next.Entries.SelectMany(Assets).ToHashSet(StringComparer.Ordinal);
            var additions = active.Except(previous).ToArray();
            if (additions.Any(id => !File.Exists(Temporary(id))))
            {
                throw new ArgumentException("Missing or expired upload.", nameof(next));
            }

            Directory.CreateDirectory(_root);
            var staging = Manifest + ".new";
            try
            {
                foreach (var id in additions)
                {
                    var path = Published(id);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.Copy(Temporary(id), path, true);
                }

                next.Revision++;
                File.WriteAllBytes(staging, JsonSerializer.SerializeToUtf8Bytes(next, JsonDefaults.Options));
                File.Move(staging, Manifest, true);
            }
            catch
            {
                DeleteFile(staging);
                foreach (var id in additions)
                {
                    DeleteFile(Published(id));
                }

                throw;
            }

            foreach (var id in additions)
            {
                DeleteFile(Temporary(id));
            }

            foreach (var id in previous.Except(active))
            {
                DeleteFile(Published(id));
            }

            return true;
        }
    }

    internal string Temporary(string id) => Path.Combine(_root, "temporary", id);

    internal string? Find(string id, User? user, bool admin)
    {
        if (!AssetName().IsMatch(id))
        {
            return null;
        }

        lock (_gate)
        {
            if (admin && File.Exists(Temporary(id)))
            {
                return Temporary(id);
            }

            var config = Read();
            if (config.Entries.Any(e => Assets(e).Contains(id, StringComparer.Ordinal)
                && (admin || (config.Enabled && user is not null && Visible(e, user)))))
            {
                var path = Published(id);
                return File.Exists(path) ? path : null;
            }

            return null;
        }
    }

    internal void Discard(string id)
    {
        lock (_gate)
        {
            if (AssetName().IsMatch(id))
            {
                DeleteFile(Temporary(id));
            }
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                Clean();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                logger.LogWarning(ex, "Unable to clean slider uploads");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    [GeneratedRegex(@"\A[a-f0-9]{32}\.(?:jpg|png|webp|mp4)\z")]
    private static partial Regex AssetName();

    private static IEnumerable<string> Assets(SliderEntry entry)
        => new[] { entry.Background, entry.Thumbnail, entry.Logo, entry.Trailer }.Where(id => AssetName().IsMatch(id));

    private static bool ValidSource(SliderEntry entry, BaseItem item, User? user)
        => entry.Media switch
        {
            "Image" => entry.Trailer.Length == 0,
            "YouTube" => Regex.IsMatch(entry.Trailer, @"\A[A-Za-z0-9_-]{11}\z"),
            "Upload" => AssetName().IsMatch(entry.Trailer) && entry.Trailer.EndsWith(".mp4", StringComparison.Ordinal),
            "Local" => Guid.TryParse(entry.Trailer, out var trailer)
                && item.GetExtras([ExtraType.Trailer], user).Any(t => t.Id.Equals(trailer)),
            _ => false
        };

    private bool Visible(SliderEntry entry, User user)
    {
        if (!entry.Enabled)
        {
            return false;
        }

        var item = library.GetItemById<BaseItem>(entry.ItemId, user);
        return item is Movie or Series && item.GetPlayAccess(user) != PlayAccess.None && ValidSource(entry, item, user);
    }

    private string Published(string id)
        => Path.Combine(_root, id.EndsWith(".mp4", StringComparison.Ordinal) ? "videos" : "images", id);

    private void Clean()
    {
        lock (_gate)
        {
            if (!Directory.Exists(_root))
            {
                return;
            }

            var active = Read().Entries.SelectMany(Assets).ToHashSet(StringComparer.Ordinal);
            foreach (var folder in new[] { "temporary", "images", "videos" })
            {
                var path = Path.Combine(_root, folder);
                if (!Directory.Exists(path))
                {
                    continue;
                }

                foreach (var file in Directory.EnumerateFiles(path))
                {
                    var id = Path.GetFileName(file);
                    if (folder == "temporary")
                    {
                        var name = id.EndsWith(".part", StringComparison.Ordinal) ? id[..^5] : id;
                        if (AssetName().IsMatch(name) && File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-1))
                        {
                            DeleteFile(file);
                        }
                    }
                    else if (AssetName().IsMatch(id) && !active.Contains(id))
                    {
                        DeleteFile(file);
                    }
                }
            }
        }
    }

    private void DeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Slider file removal deferred until the next cleanup");
        }
    }
}
