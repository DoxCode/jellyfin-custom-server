using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using MediaBrowser.Common.Extensions;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Controller.Tests.Subtitles;

public class DoxflixOptionsTests
{
    [Theory]
    [InlineData("es-ES", "spa", "Castellano (Forced)", true)]
    [InlineData("es-419", "spa", "Castellano (Forced)", false)]
    [InlineData("es-ES", "es_MX", "Español SDH", false)]
    [InlineData("es-419", "spa", "Spanish (Latin America)", true)]
    [InlineData("es-419", "esAR", null, true)]
    [InlineData("es-ES", "esES", null, true)]
    [InlineData("es-419", null, "Español", true)]
    [InlineData("es-ES", "und", "[ESPANOL] Forzados", true)]
    [InlineData("es-419", "eng", "Spanish", true)]
    [InlineData("en", "spa", "English SDH", true)]
    [InlineData("es-ES", "eng", "Spanish (Latino)", false)]
    [InlineData("es-419", "es-ES", "Latino", true)]
    [InlineData("es-ES", "fra", "Español de España", true)]
    [InlineData("es-ES", "fra", "Español latino", false)]
    [InlineData("en", "enUS", null, true)]
    [InlineData("en", "und", "Inglés [CC]", true)]
    [InlineData("fr", "fre", "Full", true)]
    [InlineData("de", "und", "Deutsch (SDH)", true)]
    [InlineData("de", "und", "Español de España", false)]
    [InlineData("de", "ger", null, true)]
    [InlineData("pt-BR", "por", "Português (Portugal)", false)]
    [InlineData("pt-BR", "por", "Brazilian Portuguese", true)]
    [InlineData("ja", null, "日本語", true)]
    [InlineData("es-ES", "ita", "Special SDH", false)]
    [InlineData("en", "eng-US", "Full", true)]
    [InlineData("es-419", "espLATAM", "Full", true)]
    [InlineData("es-ES", "spa-LA", "Full", false)]
    [InlineData("zh-cn", "zh-Hant", "Traditional Chinese", false)]
    [InlineData("zh-tw", "zh-Hant", null, true)]
    [InlineData("es-ES", "fr", "Français (Forced)", false)]
    [InlineData("ga", "ga", null, true)]
    [InlineData("gaa", "und", "Ga", true)]
    [InlineData("ze", "chi", "Chinese (Bilingual)", true)]
    [InlineData("ze", "zh-CN", null, false)]
    [InlineData("und", "und", "Full", true)]
    [InlineData("und", "und", "English", false)]
    [InlineData("en", null, null, false)]
    public void AllowsSubtitle_ResolvesMetadata(string selection, string? language, string? title, bool expected)
    {
        var stream = new MediaStream { Language = language, Title = title };
        Assert.Equal(expected, Enabled(selection).AllowsSubtitle(stream));
    }

    [Fact]
    public void PlaybackView_PreservesSourceAndPhysicalIndices()
    {
        var french = new MediaStream { Index = 1, Type = MediaStreamType.Subtitle, Language = "fra", IsForced = true };
        var source = new MediaSourceInfo
        {
            DefaultSubtitleStreamIndex = 1,
            MediaStreams =
            [
                new MediaStream { Index = 0, Type = MediaStreamType.Video },
                french,
                new MediaStream { Index = 2, Type = MediaStreamType.Audio, Language = "fra" },
                new MediaStream { Index = 3, Type = MediaStreamType.Subtitle, Language = "spa" },
                new MediaStream { Index = 4, Type = MediaStreamType.Subtitle, LocalizedLanguage = "English", IsExternal = true }
            ]
        };

        var options = Enabled("es-419", "en");
        var visible = options.ForPlayback(source);
        Assert.Equal(new[] { 0, 2, 3, 4 }, visible.MediaStreams.Select(s => s.Index));
        Assert.Null(visible.DefaultSubtitleStreamIndex);
        Assert.Equal(1, source.DefaultSubtitleStreamIndex);
        Assert.Equal(5, source.MediaStreams.Count);
        Assert.Throws<ResourceNotFoundException>(() => options.RequireSubtitle(french));
        Assert.Same(source, new DoxflixOptions().ForPlayback(source));
    }

    [Fact]
    public void Settings_RoundTripThroughXml()
    {
        var serializer = new XmlSerializer(typeof(DoxflixOptions));
        using var buffer = new MemoryStream();
        var options = Enabled("es-ES", "en");
        options.EnableSubtitleExtractionOnImport = true;
        serializer.Serialize(buffer, options);
        buffer.Position = 0;
        using var reader = XmlReader.Create(buffer, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var restored = Assert.IsType<DoxflixOptions>(serializer.Deserialize(reader));
        Assert.True(restored.EnableSubtitleExtractionOnImport);
        Assert.True(restored.EnableSubtitleLanguageFilter);
        Assert.Equal(new[] { "es-ES", "en" }, restored.SubtitleExtractionLanguages);
    }

    private static DoxflixOptions Enabled(params string[] languages)
        => new() { EnableSubtitleLanguageFilter = true, SubtitleExtractionLanguages = languages };
}
