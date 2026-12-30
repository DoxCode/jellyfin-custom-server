using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Presentation settings for the Doxflix slider.</summary>
public sealed class SliderConfiguration
{
    /// <summary>Gets or sets revision.</summary>
    [Range(0, 2147483647)]
    public int Revision { get; set; }

    /// <summary>Gets or sets a value indicating whether this is enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets a value indicating whether desktop is enabled.</summary>
    public bool Desktop { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether tablet is enabled.</summary>
    public bool Tablet { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether mobile is enabled.</summary>
    public bool Mobile { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether tv is enabled.</summary>
    public bool Tv { get; set; } = true;

    /// <summary>Gets or sets advance.</summary>
    [Required]
    [RegularExpression("Content|Interval|Manual")]
    public string Advance { get; set; } = "Content";

    /// <summary>Gets or sets seconds.</summary>
    [Range(1, 600)]
    public int Seconds { get; set; } = 8;

    /// <summary>Gets or sets the default video placement. Auto embeds YouTube and fills the slider for native videos.</summary>
    [Required]
    [RegularExpression("Auto|Inset|Full")]
    public string VideoLayout { get; set; } = "Auto";

    /// <summary>Gets or sets a value indicating whether autoplay is enabled.</summary>
    public bool Autoplay { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether muted is enabled.</summary>
    public bool Muted { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether loop is enabled.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether random is enabled.</summary>
    public bool Random { get; set; }

    /// <summary>Gets or sets a value indicating whether pause on hover is enabled.</summary>
    public bool PauseOnHover { get; set; } = true;

    /// <summary>Gets or sets style.</summary>
    [Required]
    public SliderStyle Style { get; set; } = new();

    /// <summary>Gets or sets entries.</summary>
    [Required]
    [MaxLength(100)]
    public IReadOnlyList<SliderEntry> Entries { get; set; } = [];
}
