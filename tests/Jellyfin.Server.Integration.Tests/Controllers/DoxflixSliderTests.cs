using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Jellyfin.Api.Doxflix;
using Jellyfin.Extensions.Json;
using Xunit;

namespace Jellyfin.Server.Integration.Tests.Controllers;

public sealed class DoxflixSliderTests(JellyfinApplicationFactory factory) : IClassFixture<JellyfinApplicationFactory>
{
    [Fact]
    public async Task Slider_ProtectsConfigurationAndValidatesRevisions()
    {
        const string Home = "/Doxflix/Slider";
        const string Url = Home + "/Configuration";
        var token = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync(Home, token);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.AddAuthHeader(await AuthHelper.CompleteStartupAsync(client));
        var json = JsonDefaults.Options;
        var initial = await client.GetFromJsonAsync<SliderConfiguration>(Url, json, token);
        Assert.NotNull(initial);
        Assert.False(initial.Enabled);
        Assert.Empty(initial.Entries);
        Assert.Equal(20, initial.Style.Solid);
        Assert.Equal(76, initial.Style.BottomDarkness);
        initial.Style.VideoFrame.Zoom = 175;
        initial.Style.MobileVideoFrame = new SliderVideoFrame { Fit = "Contain" };
        initial.Style.BottomExtent = 55;
        initial.Enabled = true;
        initial.Style.Layout = "Cinematic";
        initial.Style.ShowCarouselProgress = false;
        initial.VideoLayout = "Full";
        using var published = await client.PutAsJsonAsync(Url, initial, json, token);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        using var stale = await client.PutAsJsonAsync(Url, initial, json, token);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var actual = await client.GetFromJsonAsync<SliderConfiguration>(Home, json, token);
        Assert.NotNull(actual);
        Assert.Equal(1, actual.Revision);
        Assert.True(actual.Enabled);
        Assert.Equal("Cinematic", actual.Style.Layout);
        Assert.False(actual.Style.ShowCarouselProgress);
        Assert.Equal("Full", actual.VideoLayout);
        Assert.Equal(175, actual.Style.VideoFrame.Zoom);
        Assert.Equal("Contain", actual.Style.MobileVideoFrame?.Fit);
        Assert.Equal(55, actual.Style.BottomExtent);
        actual.Style.VideoFrame.Zoom = 301;
        using var invalidZoom = await client.PutAsJsonAsync(Url, actual, json, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidZoom.StatusCode);
        actual.Style.VideoFrame.Zoom = 100;
        actual.Entries = [new SliderEntry { ItemId = Guid.NewGuid(), Shading = new SliderShading { Solid = -1 } }];
        using var invalidShade = await client.PutAsJsonAsync(Url, actual, json, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidShade.StatusCode);
        Assert.Contains("Solid", await invalidShade.Content.ReadAsStringAsync(token), StringComparison.Ordinal);
        actual.Entries = [];
        actual.Style.Layout = "Unknown";
        using var invalidLayout = await client.PutAsJsonAsync(Url, actual, json, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidLayout.StatusCode);
        actual.Style.Layout = "Panoramic";
        actual.Entries = [new SliderEntry { ItemId = Guid.NewGuid(), StartSeconds = 15, EndSeconds = 15 }];
        using var invalidClip = await client.PutAsJsonAsync(Url, actual, json, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidClip.StatusCode);
        Assert.Contains("EndSeconds", await invalidClip.Content.ReadAsStringAsync(token), StringComparison.Ordinal);
        actual.Entries = [new SliderEntry { ItemId = Guid.NewGuid(), Background = "../configuration.json" }];
        using var invalid = await client.PutAsJsonAsync(Url, actual, json, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var missing = await client.GetAsync(Home + "/Assets/configuration.json", token);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var media = new ByteArrayContent([1, 2, 3]);
        media.Headers.ContentType = new("video/mp4");
        using var invalidUpload = await client.PostAsync(Home + "/Assets", media, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalidUpload.StatusCode);
    }
}
