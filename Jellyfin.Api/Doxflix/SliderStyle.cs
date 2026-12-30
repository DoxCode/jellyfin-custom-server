using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Presentation settings for the Doxflix slider.</summary>
public sealed class SliderStyle
{
    /// <summary>Gets or sets the slider layout independently of the color profile.</summary>
    [Required]
    [RegularExpression("Panoramic|Cinematic")]
    public string Layout { get; set; } = "Panoramic";

    /// <summary>Gets or sets a value indicating whether to show panoramic thumbnails.</summary>
    public bool ShowThumbnails { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether to show the carousel progress line.</summary>
    public bool ShowCarouselProgress { get; set; } = true;

    /// <summary>Gets or sets profile.</summary>
    [Required]
    [RegularExpression("Doxflix|Theme|Custom")]
    public string Profile { get; set; } = "Doxflix";

    /// <summary>Gets or sets accent.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string Accent { get; set; } = "#FFB000";

    /// <summary>Gets or sets text color.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string TextColor { get; set; } = "#FFFFFF";

    /// <summary>Gets or sets shade.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string Shade { get; set; } = "#000000";

    /// <summary>Gets or sets darkness.</summary>
    [Range(0, 100)]
    public int Darkness { get; set; } = 95;

    /// <summary>Gets or sets gradient.</summary>
    [Range(20, 100)]
    public int Gradient { get; set; } = 62;

    /// <summary>Gets or sets desktop height.</summary>
    [Range(25, 85)]
    public int DesktopHeight { get; set; } = 37;

    /// <summary>Gets or sets tablet height.</summary>
    [Range(30, 85)]
    public int TabletHeight { get; set; } = 44;

    /// <summary>Gets or sets mobile height.</summary>
    [Range(35, 90)]
    public int MobileHeight { get; set; } = 54;

    /// <summary>Gets or sets tv height.</summary>
    [Range(30, 85)]
    public int TvHeight { get; set; } = 42;

    /// <summary>Gets or sets margin.</summary>
    [Range(1, 12)]
    public int Margin { get; set; } = 5;

    /// <summary>Gets or sets width.</summary>
    [Range(24, 55)]
    public int Width { get; set; } = 34;

    /// <summary>Gets or sets logo width.</summary>
    [Range(100, 650)]
    public int LogoWidth { get; set; } = 360;

    /// <summary>Gets or sets logo height.</summary>
    [Range(36, 180)]
    public int LogoHeight { get; set; } = 76;

    /// <summary>Gets or sets alignment.</summary>
    [Required]
    [RegularExpression("Left|Center|Right")]
    public string Alignment { get; set; } = "Left";

    /// <summary>Gets or sets font size.</summary>
    [Range(12, 26)]
    public int FontSize { get; set; } = 15;

    /// <summary>Gets or sets lines.</summary>
    [Range(1, 6)]
    public int Lines { get; set; } = 3;

    /// <summary>Gets or sets button shape.</summary>
    [Required]
    [RegularExpression("Bevel|Square|Rounded|Pill")]
    public string ButtonShape { get; set; } = "Bevel";

    /// <summary>Gets or sets button size.</summary>
    [Range(12, 24)]
    public int ButtonSize { get; set; } = 16;

    /// <summary>Gets or sets button border.</summary>
    [Range(0, 5)]
    public int ButtonBorder { get; set; } = 1;

    /// <summary>Gets or sets button text.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string ButtonText { get; set; } = "#090909";

    /// <summary>Gets or sets a value indicating whether icons is enabled.</summary>
    public bool Icons { get; set; } = true;

    /// <summary>Gets or sets thumbnails.</summary>
    [Range(1, 8)]
    public int Thumbnails { get; set; } = 4;

    /// <summary>Gets or sets thumb width.</summary>
    [Range(80, 200)]
    public int ThumbWidth { get; set; } = 126;

    /// <summary>Gets or sets gap.</summary>
    [Range(4, 26)]
    public int Gap { get; set; } = 10;

    /// <summary>Gets or sets side.</summary>
    [Required]
    [RegularExpression("Right|Left")]
    public string Side { get; set; } = "Right";

    /// <summary>Gets or sets highlight.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string Highlight { get; set; } = "#FFB000";

    /// <summary>Gets or sets a value indicating whether controls is enabled.</summary>
    public bool Controls { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether progress is enabled.</summary>
    public bool Progress { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether times is enabled.</summary>
    public bool Times { get; set; } = true;

    /// <summary>Gets or sets control color.</summary>
    [Required]
    [RegularExpression("#[a-fA-F0-9]{6}")]
    public string ControlColor { get; set; } = "#FFFFFF";

    /// <summary>Gets or sets transition.</summary>
    [Required]
    [RegularExpression("Fade|Slide|None")]
    public string Transition { get; set; } = "Fade";

    /// <summary>Gets or sets transition ms.</summary>
    [Range(0, 2000)]
    public int TransitionMs { get; set; } = 450;
}
