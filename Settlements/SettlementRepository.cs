using Microsoft.Data.SqlClient;

namespace PopelnuhApi.Settlements;

public interface ISettlementRepository
{
    Task<IReadOnlyList<SettlementCandidate>> GetCandidatesAsync(
        ISettlementSpecification specification,
        CancellationToken cancellationToken);
}

public sealed class SqlSettlementRepository(string connectionString) : ISettlementRepository
{
    public async Task<IReadOnlyList<SettlementCandidate>> GetCandidatesAsync(
        ISettlementSpecification specification,
        CancellationToken cancellationToken)
    {
        var query = $"""
            SELECT id, name, name_alt, first_letter, local_type, district_borough,
                   county_unitary, country, lat, lng
            FROM dbo.settlements
            WHERE {specification.ToSql()}
            ORDER BY first_letter, id;
            """;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);
        foreach (var parameter in specification.Parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var candidates = new List<SettlementCandidate>();
        while (await reader.ReadAsync(cancellationToken))
        {
            candidates.Add(new SettlementCandidate(
                Convert.ToString(reader["id"], System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                reader.GetString(reader.GetOrdinal("name")),
                GetNullableString(reader, "name_alt"),
                reader.GetString(reader.GetOrdinal("first_letter")),
                reader.GetString(reader.GetOrdinal("local_type")),
                GetNullableString(reader, "district_borough"),
                GetNullableString(reader, "county_unitary"),
                GetNullableString(reader, "country"),
                Convert.ToDouble(reader["lat"], System.Globalization.CultureInfo.InvariantCulture),
                Convert.ToDouble(reader["lng"], System.Globalization.CultureInfo.InvariantCulture)));
        }

        return candidates;
    }

    private static string? GetNullableString(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }
}
