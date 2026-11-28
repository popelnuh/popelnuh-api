using Microsoft.AspNetCore.Http.HttpResults;

namespace PopelnuhApi.Datasets;

public static class DatasetEndpoints
{
    public static RouteGroupBuilder MapDatasetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/datasets")
            .WithTags("Datasets");

        group.MapGet("/", GetAllDatasets)
            .WithName("GetDatasets");

        group.MapGet("/{slug}", GetDatasetBySlug)
            .WithName("GetDatasetBySlug");

        return group;
    }

    private static Ok<IReadOnlyList<DatasetSummary>> GetAllDatasets(
        string? category,
        IDatasetRepository repository)
    {
        var results = repository.GetAll(category);
        return TypedResults.Ok(results);
    }

    private static Results<Ok<DatasetSummary>, NotFound> GetDatasetBySlug(
        string slug,
        IDatasetRepository repository)
    {
        var dataset = repository.GetBySlug(slug);
        return dataset is not null
            ? TypedResults.Ok(dataset)
            : TypedResults.NotFound();
    }
}