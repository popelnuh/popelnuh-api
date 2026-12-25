using Microsoft.Data.SqlClient;

namespace PopelnuhApi.Settlements;

public interface ISettlementRepository
{
    Task<SettlementFeatureCollection> GetRandomByLetterAsync(CancellationToken cancellationToken);
}

public sealed class SqlSettlementRepository(string connectionString) : ISettlementRepository
{
    private const string Query = """
        SELECT id, name, name_alt, first_letter, local_type, district_borough,
               county_unitary, country, lat, lng
        FROM
        (
            SELECT id, name, name_alt, first_letter, local_type, district_borough,
                   county_unitary, country, lat, lng,
                   ROW_NUMBER() OVER (PARTITION BY first_letter ORDER BY NEWID()) AS rn
            FROM dbo.settlements
            WHERE first_letter BETWEEN 'A' AND 'Z'
              AND local_type IN ('City', 'Town', 'Village')
        ) AS RandomSettlements
        WHERE rn = 1
        ORDER BY first_letter;
        """;

    public async Task<SettlementFeatureCollection> GetRandomByLetterAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(Query, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var features = new List<SettlementFeature>();
        while (await reader.ReadAsync(cancellationToken))
        {
            features.Add(new SettlementFeature(
                "Feature",
                new SettlementGeometry(
                    "Point",
                    [Convert.ToDouble(reader["lng"]), Convert.ToDouble(reader["lat"])]),
                new SettlementProperties(
                    Convert.ToString(reader["id"], System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                    reader.GetString(reader.GetOrdinal("name")),
                    GetNullableString(reader, "name_alt"),
                    reader.GetString(reader.GetOrdinal("first_letter")),
                    reader.GetString(reader.GetOrdinal("local_type")),
                    GetNullableString(reader, "district_borough"),
                    GetNullableString(reader, "county_unitary"),
                    GetNullableString(reader, "country"))));
        }

        return new SettlementFeatureCollection("FeatureCollection", features.Count, features);
    }

    private static string? GetNullableString(SqlDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }
}
