namespace PopelnuhApi.Settlements;

public sealed record SettlementCandidate(
    string Id,
    string Name,
    string? NameAlt,
    string FirstLetter,
    string LocalType,
    string? District,
    string? County,
    string? Country,
    double Latitude,
    double Longitude);
