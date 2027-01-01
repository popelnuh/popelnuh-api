using Microsoft.AspNetCore.Mvc;

namespace PopelnuhApi.Settlements;

public sealed record SettlementQueryOptions
{
    [FromQuery(Name = "minDistanceKm")]
    public double? MinDistanceKm { get; init; } = 0;

    [FromQuery(Name = "includeContainsX")]
    public bool? IncludeContainsXQuery { get; init; }

    public bool IncludeContainsX => IncludeContainsXQuery ?? false;

    [FromQuery(Name = "country")]
    public string? Country { get; init; }

    [FromQuery(Name = "localTypes")]
    public string[]? LocalTypes { get; init; }
}
