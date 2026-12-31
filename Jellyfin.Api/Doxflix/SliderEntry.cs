using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Api.Doxflix;

/// <summary>Presentation settings for the Doxflix slider.</summary>
public sealed class SliderEntry : IValidatableObject
{
    /// <summary>Gets or sets item id.</summary>
    [Required(AllowEmptyStrings = true)]
    public Guid ItemId { get; set; }

    /// <summary>Gets or sets a value indicating whether this is enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets background.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression(@"(?:[a-f0-9]{32}\.(?:jpg|png|webp)|(?:Primary|Backdrop|Thumb|Logo|Art|Banner)/[0-9]{1,5})")]
    public string Background { get; set; } = string.Empty;

    /// <summary>Gets or sets thumbnail.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression(@"(?:[a-f0-9]{32}\.(?:jpg|png|webp)|(?:Primary|Backdrop|Thumb|Logo|Art|Banner)/[0-9]{1,5})")]
    public string Thumbnail { get; set; } = string.Empty;

    /// <summary>Gets or sets logo.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression(@"(?:[a-f0-9]{32}\.(?:jpg|png|webp)|(?:Primary|Backdrop|Thumb|Logo|Art|Banner)/[0-9]{1,5}|Text)")]
    public string Logo { get; set; } = string.Empty;

    /// <summary>Gets or sets media.</summary>
    [Required]
    [RegularExpression("Image|Upload|Local|YouTube")]
    public string Media { get; set; } = "Image";

    /// <summary>Gets or sets trailer.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string Trailer { get; set; } = string.Empty;

    /// <summary>Gets or sets the video placement override.</summary>
    [Required]
    [RegularExpression("Inherit|Inset|Full")]
    public string VideoLayout { get; set; } = "Inherit";

    /// <summary>Gets or sets the optional video framing override.</summary>
    public SliderVideoFrame? VideoFrame { get; set; }

    /// <summary>Gets or sets optional mobile video framing.</summary>
    public SliderVideoFrame? MobileVideoFrame { get; set; }

    /// <summary>Gets or sets optional shading for this slide.</summary>
    public SliderShading? Shading { get; set; }

    /// <summary>Gets or sets the video autoplay override.</summary>
    [Required]
    [RegularExpression("Inherit|On|Off")]
    public string VideoAutoplay { get; set; } = "Inherit";

    /// <summary>Gets or sets the start position in seconds from the beginning of the trailer.</summary>
    [Range(0, int.MaxValue)]
    public int StartSeconds { get; set; }

    /// <summary>Gets or sets the absolute end position in seconds, or null to play to the end.</summary>
    [Range(1, int.MaxValue)]
    public int? EndSeconds { get; set; }

    /// <summary>Gets or sets description mode.</summary>
    [Required]
    [RegularExpression("Auto|Custom|Hidden")]
    public string DescriptionMode { get; set; } = "Auto";

    /// <summary>Gets or sets description.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(3000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether show play is enabled.</summary>
    public bool ShowPlay { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether show info is enabled.</summary>
    public bool ShowInfo { get; set; } = true;

    /// <summary>Gets or sets play label.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string PlayLabel { get; set; } = string.Empty;

    /// <summary>Gets or sets info label.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(100)]
    public string InfoLabel { get; set; } = string.Empty;

    /// <summary>Gets or sets seconds.</summary>
    [Range(0, 600)]
    public int Seconds { get; set; }

    /// <summary>Gets or sets x.</summary>
    [Range(0, 100)]
    public int X { get; set; } = 50;

    /// <summary>Gets or sets y.</summary>
    [Range(0, 100)]
    public int Y { get; set; } = 50;

    /// <summary>Gets or sets badges.</summary>
    [Required]
    [MaxLength(2)]
    public IReadOnlyList<SliderBadge> Badges { get; set; } = [];

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndSeconds <= StartSeconds)
        {
            yield return new ValidationResult("The trailer end must be after its start.", [nameof(EndSeconds)]);
        }
    }
}
