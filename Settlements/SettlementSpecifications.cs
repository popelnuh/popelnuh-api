namespace PopelnuhApi.Settlements;

public interface ISettlementSpecification
{
    string ToSql();
    IReadOnlyList<SettlementSqlParameter> Parameters { get; }
}

public sealed record SettlementSqlParameter(string Name, object Value);

public sealed class CompositeSettlementSpecification(
    IReadOnlyList<ISettlementSpecification> specifications) : ISettlementSpecification
{
    public IReadOnlyList<SettlementSqlParameter> Parameters =>
        specifications.SelectMany(specification => specification.Parameters).ToArray();

    public string ToSql() =>
        string.Join(" AND ", specifications.Select(specification => $"({specification.ToSql()})"));
}

public sealed class SettlementLetterSpecification(bool includeContainsX) : ISettlementSpecification
{
    public string ToSql() => includeContainsX
        ? "(first_letter BETWEEN 'A' AND 'Z' OR UPPER(name) LIKE @ContainsXPattern)"
        : "first_letter BETWEEN 'A' AND 'Z'";

    public IReadOnlyList<SettlementSqlParameter> Parameters => includeContainsX
        ? [new SettlementSqlParameter("@ContainsXPattern", "%X%")]
        : [];
}

public sealed class SettlementCountrySpecification(string country) : ISettlementSpecification
{
    public string ToSql() => "country = @Country";

    public IReadOnlyList<SettlementSqlParameter> Parameters =>
        [new SettlementSqlParameter("@Country", country)];
}

public sealed class SettlementLocalTypesSpecification(IReadOnlyList<string> localTypes)
    : ISettlementSpecification
{
    public string ToSql() =>
        $"local_type IN ({string.Join(", ", LocalTypeParameters.Select(parameter => parameter.Name))})";

    public IReadOnlyList<SettlementSqlParameter> Parameters => LocalTypeParameters;

    private IReadOnlyList<SettlementSqlParameter> LocalTypeParameters =>
        localTypes
            .Select((localType, index) => new SettlementSqlParameter($"@LocalType{index}", localType))
            .ToArray();
}

public static class SettlementSpecifications
{
    private static readonly string[] DefaultLocalTypes = ["City", "Town", "Village"];

    public static IReadOnlyList<string> ResolveLocalTypes(string[]? localTypes)
    {
        var requestedTypes = localTypes?
            .Where(localType => !string.IsNullOrWhiteSpace(localType))
            .Select(localType => localType.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return requestedTypes is { Length: > 0 } ? requestedTypes : DefaultLocalTypes;
    }

    public static ISettlementSpecification ForQuery(SettlementQueryOptions options)
    {
        var specifications = new List<ISettlementSpecification>
        {
            new SettlementLetterSpecification(options.IncludeContainsX)
        };

        if (!string.IsNullOrWhiteSpace(options.Country))
        {
            specifications.Add(new SettlementCountrySpecification(options.Country.Trim()));
        }

        specifications.Add(new SettlementLocalTypesSpecification(ResolveLocalTypes(options.LocalTypes)));
        return new CompositeSettlementSpecification(specifications);
    }
}
