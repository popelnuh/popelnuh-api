using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PopelnuhApi.Datasets;

namespace PopelnuhApi.Tests;

public class DatasetEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetDatasets_ReturnsAllDatasets()
    {
        var response = await _client.GetAsync("/api/datasets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var datasets = await response.Content.ReadFromJsonAsync<List<DatasetSummary>>();
        Assert.NotNull(datasets);
        Assert.True(datasets.Count >= 5);
    }

    [Fact]
    public async Task GetDatasets_FiltersByCategory()
    {
        var datasets = await _client.GetFromJsonAsync<List<DatasetSummary>>("/api/datasets?category=education");

        Assert.NotNull(datasets);
        Assert.NotEmpty(datasets);
        Assert.All(datasets, d => Assert.Equal("education", d.Category));
    }

    [Fact]
    public async Task GetDatasetBySlug_ReturnsNotFound_WhenMissing()
    {
        var response = await _client.GetAsync("/api/datasets/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}