using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;

namespace PopelnuhApi.Settlements;

public static class SettlementEndpoints
{
    public static RouteGroupBuilder MapSettlementEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/settlements")
            .WithTags("Settlements");

        group.MapGet("/alphabet", GetAlphabet)
            .WithName("GetRandomSettlementByLetter")
            .WithSummary("Get one random UK settlement for each letter")
            .WithDescription("Returns a GeoJSON FeatureCollection containing one settlement for each available letter.")
            .Produces<SettlementFeatureCollection>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces<DatabaseWakingResponse>(StatusCodes.Status503ServiceUnavailable);

        return group;
    }

    private static async Task<Results<
        Ok<SettlementFeatureCollection>,
        ProblemHttpResult,
        JsonHttpResult<DatabaseWakingResponse>>> GetAlphabet(
        [AsParameters] SettlementQueryOptions options,
        ISettlementRepository repository,
        SettlementAlphabetService alphabetService,
        HttpContext httpContext,
        ILogger<SettlementAlphabetService> logger,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers["Cache-Control"] = "no-store";

        if (options.MinDistanceKm is double minDistanceKm
            && (!double.IsFinite(minDistanceKm) || minDistanceKm < 0 || minDistanceKm > 200))
        {
            return TypedResults.Problem(
                title: "Invalid query parameter",
                detail: "minDistanceKm must be between 0 and 200.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            var candidates = await repository.GetCandidatesAsync(
                SettlementSpecifications.ForQuery(options),
                cancellationToken);
            var featureCollection = alphabetService.Select(candidates, options);
            return TypedResults.Ok(featureCollection);
        }
        catch (SqlException exception) when (exception.Number == -2)
        {
            logger.LogWarning(exception, "The uk_places database timed out while returning random settlements.");
            return TypedResults.Json(
                new DatabaseWakingResponse("Database is waking up, please retry in a few seconds."),
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}

/// <summary>A GeoJSON FeatureCollection of UK settlements.</summary>
public sealed record SettlementFeatureCollection(
    string Type,
    int Count,
    IReadOnlyList<SettlementFeature> Features,
    [property: System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    SettlementMetadata? Metadata = null);

/// <summary>Selection details added without changing the GeoJSON feature contract.</summary>
public sealed record SettlementMetadata(
    double RequestedMinDistanceKm,
    IReadOnlyList<string> RelaxedLetters,
    bool IncludeContainsX,
    SettlementFilters Filters);

/// <summary>The effective filters used to query settlements.</summary>
public sealed record SettlementFilters(
    string? Country,
    IReadOnlyList<string> LocalTypes);

/// <summary>A GeoJSON feature representing a settlement.</summary>
public sealed record SettlementFeature(
    string Type,
    SettlementGeometry Geometry,
    SettlementProperties Properties);

/// <summary>A GeoJSON point with longitude-first coordinates.</summary>
public sealed record SettlementGeometry(
    string Type,
    double[] Coordinates);

/// <summary>Settlement attributes included in a GeoJSON feature.</summary>
public sealed record SettlementProperties(
    string Id,
    string Name,
    string? NameAlt,
    string Letter,
    string LocalType,
    string? District,
    string? County,
    string? Country);

/// <summary>A user-facing message returned when the database is temporarily unavailable.</summary>
public sealed record DatabaseWakingResponse(string Message);
