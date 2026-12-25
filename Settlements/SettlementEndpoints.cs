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
            .WithDescription("Returns a GeoJSON FeatureCollection containing one random city, town, or village for each available letter.")
            .Produces<SettlementFeatureCollection>()
            .Produces<DatabaseWakingResponse>(StatusCodes.Status503ServiceUnavailable);

        return group;
    }

    private static async Task<Results<Ok<SettlementFeatureCollection>, JsonHttpResult<DatabaseWakingResponse>>> GetAlphabet(
        ISettlementRepository repository,
        HttpContext httpContext,
        ILogger<SqlSettlementRepository> logger,
        CancellationToken cancellationToken)
    {
        httpContext.Response.Headers["Cache-Control"] = "no-store";

        try
        {
            var featureCollection = await repository.GetRandomByLetterAsync(cancellationToken);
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
    IReadOnlyList<SettlementFeature> Features);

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
