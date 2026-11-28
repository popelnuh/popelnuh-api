namespace PopelnuhApi.Datasets;

public record DatasetSummary(
    string Slug,
    string Title,
    string Category,
    string Description,
    int CountryCount
);

public interface IDatasetRepository
{
    IReadOnlyList<DatasetSummary> GetAll(string? category = null);
    DatasetSummary? GetBySlug(string slug);
}

public class InMemoryDatasetRepository : IDatasetRepository
{
    private static readonly List<DatasetSummary> Datasets =
    [
        new("school-uniforms", "School Uniforms in Europe", "education", "Mandatory vs. optional uniform policies across European countries.", 35),
        new("free-school-meals", "Free School Meals", "education", "Universal and means-tested school meal provision across Europe.", 32),
        new("summer-holidays", "School Summer Holiday Lengths", "education", "Typical duration of summer school breaks in weeks.", 38),
        new("world-travel", "Visited Countries", "travel", "Personal travel history across 38 countries.", 38),
        new("thor-heyerdahl", "Thor Heyerdahl Expeditions", "travel", "Reconstructed GeoJSON routes of the Kon-Tiki and Aku-Aku voyages.", 5)
    ];

    public IReadOnlyList<DatasetSummary> GetAll(string? category = null)
    {
        if (string.IsNullOrWhiteSpace(category))
            return Datasets;

        return Datasets
            .Where(d => d.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public DatasetSummary? GetBySlug(string slug) =>
        Datasets.FirstOrDefault(d => d.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
}