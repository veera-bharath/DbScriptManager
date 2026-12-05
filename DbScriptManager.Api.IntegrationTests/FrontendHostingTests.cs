using System.Net;
using DbScriptManager.Api.IntegrationTests.Infrastructure;

namespace DbScriptManager.Api.IntegrationTests;

/// <summary>The API serves the built Angular app; deep links fall back to index.html, API routes don't.</summary>
public class FrontendHostingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Script_files_are_served_as_javascript()
    {
        var response = await factory.CreateHttpsClient().GetAsync("/main.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/projects/123")]
    [InlineData("/databases/abc")]
    public async Task App_routes_return_the_index_page(string path)
    {
        var response = await factory.CreateHttpsClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unknown_api_routes_are_not_answered_with_the_index_page()
    {
        var response = await factory.Admin.PostJsonAsync("/v1/Projects/DoesNotExist");

        // API versioning answers 404 or 405 for an unknown action; either way it's an API error, not the app.
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.NotEqual("text/html", response.Content.Headers.ContentType?.MediaType);
    }
}
