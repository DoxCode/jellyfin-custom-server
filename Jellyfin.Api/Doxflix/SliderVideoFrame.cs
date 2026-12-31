using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Framing for full background videos, independent of the still image.</summary>
public sealed class SliderVideoFrame
{
    /// <summary>Gets or sets the aspect-preserving sizing mode.</summary>
    [Required]
    [RegularExpression("Cover|Contain")]
    public string Fit { get; set; } = "Cover";

    /// <summary>Gets or sets magnification as a percentage in cover mode.</summary>
    [Range(100, 300)]
    public int Zoom { get; set; } = 100;

    /// <summary>Gets or sets horizontal focus, falling back to the image position.</summary>
    [Range(0, 100)]
    public int? X { get; set; }

    /// <summary>Gets or sets vertical focus, falling back to the image position.</summary>
    [Range(0, 100)]
    public int? Y { get; set; }
}
