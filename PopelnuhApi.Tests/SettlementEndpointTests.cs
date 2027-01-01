using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PopelnuhApi.Settlements;

namespace PopelnuhApi.Tests;

public class SettlementEndpointTests
{
    [Fact]
    public async Task GetAlphabet_ReturnsGeoJsonAndDisablesCaching()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ISettlementRepository>();
                services.AddSingleton<ISettlementRepository>(new StubSettlementRepository());
            }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/settlements/alphabet");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.GetValues("Cache-Control").Single());

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("FeatureCollection", root.GetProperty("type").GetString());
        Assert.Equal(1, root.GetProperty("count").GetInt32());

        var feature = root.GetProperty("features")[0];
        Assert.Equal("Feature", feature.GetProperty("type").GetString());
        Assert.Equal("Point", feature.GetProperty("geometry").GetProperty("type").GetString());
        Assert.Equal(
            new[] { -1.2, 51.5 },
            feature.GetProperty("geometry").GetProperty("coordinates")
                .EnumerateArray().Select(coordinate => coordinate.GetDouble()));

        var properties = feature.GetProperty("properties");
        Assert.Equal("42", properties.GetProperty("id").GetString());
        Assert.Equal("Abingdon", properties.GetProperty("name").GetString());
        Assert.True(properties.GetProperty("nameAlt").ValueKind == JsonValueKind.Null);
        Assert.True(properties.GetProperty("district").ValueKind == JsonValueKind.Null);
        Assert.Equal("A", properties.GetProperty("letter").GetString());
        var metadata = root.GetProperty("metadata");
        Assert.Equal(0, metadata.GetProperty("requestedMinDistanceKm").GetDouble());
        Assert.False(metadata.GetProperty("includeContainsX").GetBoolean());
    }

    [Fact]
    public async Task GetAlphabet_BindsValidQueryOptions()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ISettlementRepository>();
                services.AddSingleton<ISettlementRepository>(new StubSettlementRepository());
            }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/api/settlements/alphabet?minDistanceKm=200&includeContainsX=true&country=England&localTypes=Town&localTypes=Village");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var metadata = document.RootElement.GetProperty("metadata");
        Assert.Equal(200, metadata.GetProperty("requestedMinDistanceKm").GetDouble());
        Assert.True(metadata.GetProperty("includeContainsX").GetBoolean());
        Assert.Equal("England", metadata.GetProperty("filters").GetProperty("country").GetString());
        Assert.Equal(
            new[] { "Town", "Village" },
            metadata.GetProperty("filters").GetProperty("localTypes")
                .EnumerateArray().Select(value => value.GetString()));
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("200.1")]
    [InlineData("NaN")]
    public async Task GetAlphabet_ReturnsProblemDetailsForOutOfRangeDistance(string minDistanceKm)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ISettlementRepository>();
                services.AddSingleton<ISettlementRepository>(new StubSettlementRepository());
            }));
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/settlements/alphabet?minDistanceKm={minDistanceKm}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, (int?)body?["status"]);
        Assert.Contains("minDistanceKm", (string?)body?["detail"]);
    }

    private sealed class StubSettlementRepository : ISettlementRepository
    {
        public Task<IReadOnlyList<SettlementCandidate>> GetCandidatesAsync(
            ISettlementSpecification specification,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SettlementCandidate>>(
            [
                new SettlementCandidate("42", "Abingdon", null, "A", "Town", null, null, null, 51.5, -1.2)
            ]);
    }
}
