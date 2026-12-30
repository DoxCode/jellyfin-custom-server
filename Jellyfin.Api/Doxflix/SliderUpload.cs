using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.MediaEncoding;

namespace Jellyfin.Api.Doxflix;

/// <summary>Validates staged media with Jellyfin's configured probe.</summary>
public sealed class SliderUpload(SliderStore store, IMediaEncoder encoder)
{
    internal const int VideoLimit = 500 * 1024 * 1024;
    internal const int ImageLimit = 20 * 1024 * 1024;

    internal async Task<string?> StageAsync(Stream input, string extension, CancellationToken token)
    {
        var id = $"{Guid.NewGuid():N}.{extension}";
        var path = store.Temporary(id);
        var part = path + ".part";
        Directory.CreateDirectory(Path.GetDirectoryName(part)!);
        try
        {
            var output = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            await using (output.ConfigureAwait(false))
            {
                var limit = extension == "mp4" ? VideoLimit : ImageLimit;
                var buffer = new byte[81920];
                int read;
                while ((read = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
                {
                    if (output.Length + read > limit)
                    {
                        return null;
                    }

                    await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                }
            }

            if (string.IsNullOrEmpty(encoder.ProbePath) || !await CheckAsync(part, extension, token).ConfigureAwait(false))
            {
                return null;
            }

            File.Move(part, path);
            return id;
        }
        catch (Win32Exception)
        {
            return null;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            File.Delete(part);
        }
    }

    private async Task<bool> CheckAsync(string path, string extension, CancellationToken token)
    {
        var header = new byte[12];
        var input = File.OpenRead(path);
        await using (input.ConfigureAwait(false))
        {
            if (await input.ReadAtLeastAsync(header, header.Length, false, token).ConfigureAwait(false) < header.Length)
            {
                return false;
            }
        }

        var format = extension switch
        {
            "mp4" when header.AsSpan(4, 4).SequenceEqual("ftyp"u8) && !header.AsSpan(8).SequenceEqual("qt  "u8) => "mov",
            "png" when header.AsSpan(1, 3).SequenceEqual("PNG"u8) && header[0] == 137 => "png_pipe",
            "webp" when header.AsSpan(8).SequenceEqual("WEBP"u8) && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) => "webp_pipe",
            "jpg" when header[0] == 255 && header[1] == 216 && header[2] == 255 => "jpeg_pipe",
            _ => null
        };
        if (format is null)
        {
            return false;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = encoder.ProbePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                ArgumentList =
                {
                    "-v", "quiet", "-protocol_whitelist", "file", "-f", format,
                    "-show_entries", "stream=codec_type,codec_name,width,height", "-of", "json", path
                }
            }
        };
        process.Start();
        try
        {
            var json = await process.StandardOutput.ReadToEndAsync(timeout.Token).ConfigureAwait(false);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                return false;
            }

            using var result = JsonDocument.Parse(json);
            if (!result.RootElement.TryGetProperty("streams", out var media))
            {
                return false;
            }

            var streams = media.EnumerateArray().ToArray();
            if (streams.Any(s => !s.TryGetProperty("codec_type", out _) || !s.TryGetProperty("codec_name", out _)))
            {
                return false;
            }

            var videos = streams.Where(s => s.GetProperty("codec_type").GetString() == "video").ToArray();
            if (videos.Length != 1 || !videos[0].TryGetProperty("width", out var width) || width.GetInt32() <= 0
                || !videos[0].TryGetProperty("height", out var height) || height.GetInt32() <= 0)
            {
                return false;
            }

            return extension != "mp4"
                || (videos[0].GetProperty("codec_name").GetString() == "h264"
                    && streams.Where(s => s.GetProperty("codec_type").GetString() == "audio").All(s => s.GetProperty("codec_name").GetString() == "aac"));
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
            }
        }
    }
}
