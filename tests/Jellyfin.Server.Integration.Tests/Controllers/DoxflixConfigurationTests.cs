using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Jellyfin.Extensions.Json;
using MediaBrowser.Controller.Configuration;
using Xunit;

namespace Jellyfin.Server.Integration.Tests.Controllers;

public sealed class DoxflixConfigurationTests : IClassFixture<JellyfinApplicationFactory>
{
    private readonly JellyfinApplicationFactory _factory;

    public DoxflixConfigurationTests(JellyfinApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task NamedConfiguration_RequiresAuthenticationAndValidatesSelection()
    {
        const string Url = "/System/Configuration/doxflix";
        var token = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();
        var options = new DoxflixOptions { EnableSubtitleLanguageFilter = true };
        using var anonymous = await client.PostAsJsonAsync(Url, options, JsonDefaults.Options, token);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.AddAuthHeader(await AuthHelper.CompleteStartupAsync(client));
        var initial = await client.GetFromJsonAsync<DoxflixOptions>(Url, JsonDefaults.Options, token);
        Assert.NotNull(initial);
        Assert.False(initial.EnableSubtitleExtractionOnImport);
        Assert.False(initial.EnableSubtitleLanguageFilter);

        using var invalid = await client.PostAsJsonAsync(Url, options, JsonDefaults.Options, token);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        options.EnableSubtitleExtractionOnImport = true;
        options.SubtitleExtractionLanguages = ["es-ES", "es-419", "en"];
        using var saved = await client.PostAsJsonAsync(Url, options, JsonDefaults.Options, token);
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        var actual = await client.GetFromJsonAsync<DoxflixOptions>(Url, JsonDefaults.Options, token);
        Assert.NotNull(actual);
        Assert.True(actual.EnableSubtitleExtractionOnImport);
        Assert.True(actual.EnableSubtitleLanguageFilter);
        Assert.Equal(options.SubtitleExtractionLanguages, actual.SubtitleExtractionLanguages);
    }
}
