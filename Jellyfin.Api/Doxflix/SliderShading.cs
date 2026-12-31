using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Background gradients shared by the style and individual slides.</summary>
public class SliderShading
{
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

    /// <summary>Gets or sets a value indicating whether to show the main gradient.</summary>
    public bool ShowGradient { get; set; } = true;

    /// <summary>Gets or sets the edge from which the gradient starts.</summary>
    [Required]
    [RegularExpression("Auto|Left|Right|Bottom")]
    public string GradientSide { get; set; } = "Auto";

    /// <summary>Gets or sets the solid portion of the gradient in percent. Older files start fading immediately.</summary>
    [Range(0, 100)]
    public int Solid { get; set; }

    /// <summary>Gets or sets a value indicating whether to shade the controls separately.</summary>
    public bool BottomShadow { get; set; } = true;

    /// <summary>Gets or sets the bottom opacity. Null uses the legacy fraction of the primary opacity.</summary>
    [Range(0, 100)]
    public int? BottomDarkness { get; set; }

    /// <summary>Gets or sets the extent of the bottom shadow in percent.</summary>
    [Range(0, 100)]
    public int BottomExtent { get; set; } = 32;
}
