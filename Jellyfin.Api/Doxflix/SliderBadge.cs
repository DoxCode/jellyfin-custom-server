using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Presentation settings for the Doxflix slider.</summary>
public sealed class SliderBadge
{
    /// <summary>Gets or sets text.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets text color.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string TextColor { get; set; } = "#FFB000";

    /// <summary>Gets or sets background.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string Background { get; set; } = "#000000";

    /// <summary>Gets or sets border.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string Border { get; set; } = "#FFB000";

    /// <summary>Gets or sets opacity.</summary>
    [Range(0, 100)]
    public int Opacity { get; set; } = 30;

    /// <summary>Gets or sets shape.</summary>
    [Required]
    [RegularExpression("Bevel|Square|Rounded|Pill")]
    public string Shape { get; set; } = "Bevel";

    /// <summary>Gets or sets a value indicating whether filled is enabled.</summary>
    public bool Filled { get; set; }

    /// <summary>Gets or sets size.</summary>
    [Range(10, 26)]
    public int Size { get; set; } = 14;

    /// <summary>Gets or sets thickness.</summary>
    [Range(0, 5)]
    public int Thickness { get; set; } = 1;

    /// <summary>Gets or sets a value indicating whether uppercase is enabled.</summary>
    public bool Uppercase { get; set; } = true;
}
