using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Api.Attributes;
using Jellyfin.Api.Constants;
using Jellyfin.Api.Doxflix;
using Jellyfin.Api.Extensions;
using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Api.Controllers;

/// <summary>Home slider and administration endpoints.</summary>
[Authorize]
[Route("Doxflix/Slider")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Tags("Doxflix")]
public class DoxflixSliderController(SliderStore store, SliderUpload upload, IUserManager users) : BaseJellyfinApiController
{
    /// <summary>List slides accessible to the signed in viewer.</summary>
    /// <returns>Visible slides and presentation settings.</returns>
    [HttpGet]
    public ActionResult<SliderConfiguration> GetDoxflixSlider()
    {
        var user = users.GetUserById(User.GetUserId());
        return user is null ? Forbid() : store.ForUser(user);
    }

    /// <summary>Read the current slider revision for editing.</summary>
    /// <returns>All slider settings.</returns>
    [HttpGet("Configuration")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public ActionResult<SliderConfiguration> GetDoxflixSliderConfiguration() => store.Read();

    /// <summary>Publish all slider settings and release unused uploads.</summary>
    /// <param name="configuration">Snapshot with expected revision.</param>
    /// <returns>The new revision or a conflict.</returns>
    [HttpPut("Configuration")]
    [Authorize(Policy = Policies.RequiresElevation)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(SliderConfiguration), StatusCodes.Status200OK)]
    public ActionResult<SliderConfiguration> UpdateDoxflixSliderConfiguration([FromBody] SliderConfiguration configuration)
        => store.Publish(configuration) ? configuration : Conflict();

    /// <summary>Stage a picture or MP4 trailer for the next save.</summary>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>The generated asset identifier.</returns>
    [HttpPost("Assets")]
    [Authorize(Policy = Policies.RequiresElevation)]
    [RequestSizeLimit(SliderUpload.VideoLimit)]
    [AcceptsFile("image/png", "image/jpeg", "image/webp", "video/mp4")]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<ActionResult<string>> UploadDoxflixSliderAsset(CancellationToken cancellationToken)
    {
        var extension = Request.ContentType switch
        {
            "image/jpeg" => "jpg",
            "image/png" => "png",
            "image/webp" => "webp",
            "video/mp4" => "mp4",
            _ => null
        };
        if (extension is null)
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType);
        }

        if (Request.ContentLength > (extension == "mp4" ? SliderUpload.VideoLimit : SliderUpload.ImageLimit))
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var id = await upload.StageAsync(Request.Body, extension, cancellationToken).ConfigureAwait(false);
        return id is null ? BadRequest() : Ok(id);
    }

    /// <summary>Stream a published asset or an administrator's preview.</summary>
    /// <param name="id">Asset identifier.</param>
    /// <returns>Media file with byte range support.</returns>
    [HttpGet("Assets/{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status206PartialContent)]
    [ProducesResponseType(StatusCodes.Status416RangeNotSatisfiable)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesFile("video/mp4", "image/png", "image/jpeg", "image/webp")]
    public ActionResult GetDoxflixSliderAsset([FromRoute] string id)
    {
        var admin = User.IsInRole(UserRoles.Administrator);
        var path = store.Find(id, admin ? null : users.GetUserById(User.GetUserId()), admin);
        if (path is null)
        {
            return NotFound();
        }

        var type = Path.GetExtension(id) switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "video/mp4"
        };
        return PhysicalFile(path, type, true);
    }

    /// <summary>Discard a staged upload without affecting published media.</summary>
    /// <param name="id">Asset identifier.</param>
    /// <returns>No content.</returns>
    [HttpDelete("Assets/{id}")]
    [Authorize(Policy = Policies.RequiresElevation)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public ActionResult DiscardDoxflixSliderAsset([FromRoute] string id)
    {
        store.Discard(id);
        return NoContent();
    }
}
