using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace MediaBrowser.Controller.Subtitles;

/// <summary>Resolves track metadata independently of the server UI language.</summary>
internal static partial class SubtitleLanguages
{
    private static readonly FrozenDictionary<string, string> Aliases = LoadAliases();

    public static bool Matches(string[] selected, string? language, string? title, string? localizedName)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ReadNames(language, found, true);
        ReadNames(title, found, false);
        ReadNames(localizedName, found, false);

        // A regional label refines a generic code, but conflicting languages remain independent.
        foreach (var tag in found)
        {
            var separator = tag.IndexOf('-', StringComparison.Ordinal);
            if (separator > 0)
            {
                if (selected.Contains(tag, StringComparer.OrdinalIgnoreCase)
                    || (tag == "zh-bilingual" && selected.Contains("ze", StringComparer.OrdinalIgnoreCase))
                    || selected.Contains(tag[..separator], StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (!found.Any(other => other.StartsWith(tag + "-", StringComparison.OrdinalIgnoreCase))
                     && selected.Any(choice => string.Equals(choice, tag, StringComparison.OrdinalIgnoreCase)
                         || (tag == "zh" && choice == "ze")
                         || choice.StartsWith(tag + "-", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return found.Count == 0 && selected.Contains("und", StringComparer.OrdinalIgnoreCase);
    }

    private static void ReadNames(string? value, HashSet<string> found, bool languageField)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var normalized = Normalize(value);
        // "Ga" is a language name, while "ga" in an ISO field means Irish.
        if (!languageField && normalized == "GA")
        {
            found.Add("gaa");
            return;
        }

        if (Aliases.TryGetValue(normalized, out var exact) && (languageField || normalized != "HI"))
        {
            found.Add(exact);
            return;
        }

        var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            // Prefer a complete label such as "Latin American Spanish" over "Latin".
            for (var length = Math.Min(5, words.Length - i); length > 0; length--)
            {
                var phrase = string.Join(' ', words, i, length);
                if (!Aliases.TryGetValue(phrase, out var tag))
                {
                    continue;
                }

                // Short prepositions in descriptive titles aren't ISO tags. HI is also a subtitle flag.
                if (length == 1 && phrase.Length == 2 && char.IsAsciiLetter(phrase[0])
                    && (phrase == "HI" || (i > 0 && words.Length > 2)))
                {
                    continue;
                }

                found.Add(tag);
                i += length - 1;
                break;
            }
        }
    }

    private static FrozenDictionary<string, string> LoadAliases()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = typeof(SubtitleLanguages).Assembly.GetManifestResourceStream("Doxflix.SubtitleLanguages")
            ?? throw new InvalidOperationException("Subtitle language catalog missing.");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var fields = line.Split('|');
            if (fields[0] == "und")
            {
                continue;
            }

            names[Normalize(fields[0])] = fields[0];
            foreach (var field in fields)
            {
                names.TryAdd(Normalize(field), fields[0]);
            }
        }

        void Add(string tag, params string[] aliases)
        {
            foreach (var alias in aliases)
            {
                names[Normalize(alias)] = tag;
            }
        }

        void Region(string tag, string region, params string[] codes)
        {
            foreach (var code in codes)
            {
                Add(tag, code + region, code + "-" + region);
            }
        }

        Add("es", "esp");
        Region("es-ES", "ES", "es", "spa", "esp");
        Add("es-ES", "Castilian", "Castellano", "Castillan", "España", "Spanish Spain", "European Spanish", "Español de España");
        foreach (var region in "419 MX AR BO CL CO CR CU DO EC GT HN NI PA PE PR PY SV UY VE US LA LAT LATAM".Split(' '))
        {
            Region("es-419", region, "es", "spa", "esp");
        }

        Add("es-419", "Latino", "Latinoamérica", "Latinoamericano", "LATAM", "Latin American Spanish");
        Add("es-419", "Spanish Latin", "Spanish Latin America", "Español latino", "Español Latinoamérica", "Spanish Mexico", "Español México", "Spanish Latin American");
        Region("pt-BR", "BR", "pt", "por");
        Region("pt-PT", "PT", "pt", "por");
        Add("pt-BR", "Brazilian Portuguese", "Português Brasileiro", "Português Brasil", "Português do Brasil");
        Add("pt-PT", "Português Portugal", "Português de Portugal", "European Portuguese");
        Region("fr-CA", "CA", "fr", "fra", "fre");
        Add("fr-CA", "frc", "French Canada", "Canadian French", "Français Canada");
        // Jellyfin lists zh-CN and zh-Hans (and zh-TW and zh-Hant) under the same display names.
        Add("zh-bilingual", "ze", "Chinese Bilingual");
        Region("zh-CN", "CN", "zh", "zho", "chi");
        Region("zh-CN", "Hans", "zh", "zho", "chi");
        Region("zh-TW", "TW", "zh", "zho", "chi");
        Region("zh-TW", "Hant", "zh", "zho", "chi");
        Region("zh-HK", "HK", "zh", "zho", "chi");
        Add("zh-CN", "Simplified Chinese", "Chinese Simplified", "Chino simplificado", "简体中文");
        Add("zh-TW", "Traditional Chinese", "Chinese Traditional", "Chino tradicional", "繁體中文");

        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            var code = culture.TwoLetterISOLanguageName;
            var name = Normalize(culture.Name);
            var separator = name.IndexOf(' ', StringComparison.Ordinal);
            if (separator > 0 && names.TryGetValue(Normalize(code), out var tag))
            {
                names.TryAdd(name, tag);
                names.TryAdd(name.Replace(" ", string.Empty, StringComparison.Ordinal), tag);
                var isoName = Normalize(culture.ThreeLetterISOLanguageName) + name[separator..];
                names.TryAdd(isoName, names[name]);
                names.TryAdd(isoName.Replace(" ", string.Empty, StringComparison.Ordinal), names[name]);
            }
        }

        return names.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static string Normalize(string value)
    {
        var text = value.Normalize(NormalizationForm.FormD).ToUpperInvariant();
        return Separators().Replace(Accents().Replace(text, string.Empty), " ").Trim();
    }

    [GeneratedRegex(@"\p{Mn}+", RegexOptions.NonBacktracking)]
    private static partial Regex Accents();

    [GeneratedRegex(@"[^\p{L}\p{N}]+", RegexOptions.NonBacktracking)]
    private static partial Regex Separators();
}
