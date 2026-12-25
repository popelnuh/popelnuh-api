using System.Net;
using System.Text.Json;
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
    }

    private sealed class StubSettlementRepository : ISettlementRepository
    {
        public Task<SettlementFeatureCollection> GetRandomByLetterAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new SettlementFeatureCollection(
                "FeatureCollection",
                1,
                [
                    new SettlementFeature(
                        "Feature",
                        new SettlementGeometry("Point", [-1.2, 51.5]),
                        new SettlementProperties("42", "Abingdon", null, "A", "Town", null, null, null))
                ]));
    }
}
