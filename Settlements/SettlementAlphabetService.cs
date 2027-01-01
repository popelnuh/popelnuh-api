namespace PopelnuhApi.Settlements;

public interface IRandomProvider
{
    int Next(int maxValue);
}

public sealed class SharedRandomProvider : IRandomProvider
{
    public int Next(int maxValue) => Random.Shared.Next(maxValue);
}

public interface ISettlementSelectionStrategy
{
    IReadOnlyList<char> OrderLetters(IReadOnlyDictionary<char, int> candidateCounts);
}

public sealed class MostConstrainedFirstSelectionStrategy : ISettlementSelectionStrategy
{
    public IReadOnlyList<char> OrderLetters(IReadOnlyDictionary<char, int> candidateCounts) =>
        candidateCounts
            .OrderBy(entry => entry.Value)
            .ThenBy(entry => entry.Key)
            .Select(entry => entry.Key)
            .ToArray();
}

public sealed class SettlementAlphabetService(
    ISettlementSelectionStrategy selectionStrategy,
    IRandomProvider randomProvider)
{
    public SettlementFeatureCollection Select(
        IReadOnlyList<SettlementCandidate> candidates,
        SettlementQueryOptions options)
    {
        var candidatesByLetter = candidates
            .Where(candidate => candidate.FirstLetter.Length == 1
                && char.ToUpperInvariant(candidate.FirstLetter[0]) is >= 'A' and <= 'Z')
            .GroupBy(candidate => char.ToUpperInvariant(candidate.FirstLetter[0]))
            .ToDictionary(group => group.Key, group => group.ToArray());

        var includeContainsX = options.IncludeContainsX;
        if (includeContainsX && !candidatesByLetter.ContainsKey('X'))
        {
            var containsX = candidates
                .Where(candidate => candidate.Name.Contains('X', StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (containsX.Length > 0)
            {
                candidatesByLetter['X'] = containsX;
            }
        }

        var orderedLetters = selectionStrategy.OrderLetters(
            candidatesByLetter.ToDictionary(entry => entry.Key, entry => entry.Value.Length));
        var selected = new List<(char Letter, SettlementCandidate Candidate)>();
        var relaxedLetters = new List<string>();
        var minimumDistanceKm = options.MinDistanceKm ?? 0;

        foreach (var letter in orderedLetters)
        {
            var letterCandidates = candidatesByLetter[letter];
            var distanceQualified = letterCandidates
                .Where(candidate => selected.All(previous =>
                    CalculateDistanceKm(candidate.Latitude, candidate.Longitude,
                        previous.Candidate.Latitude, previous.Candidate.Longitude) >= minimumDistanceKm))
                .ToArray();

            if (distanceQualified.Length > 0)
            {
                selected.Add((letter, PickRandom(distanceQualified)));
            }
            else if (letterCandidates.Length > 0)
            {
                selected.Add((letter, PickRandom(letterCandidates)));
                relaxedLetters.Add(letter.ToString());
            }
        }

        var features = selected
            .OrderBy(selection => selection.Letter)
            .Select(selection => ToFeature(selection.Letter, selection.Candidate))
            .ToArray();

        return new SettlementFeatureCollection(
            "FeatureCollection",
            features.Length,
            features,
            new SettlementMetadata(
                minimumDistanceKm,
                relaxedLetters.OrderBy(letter => letter, StringComparer.Ordinal).ToArray(),
                includeContainsX,
                new SettlementFilters(
                    string.IsNullOrWhiteSpace(options.Country) ? null : options.Country.Trim(),
                    SettlementSpecifications.ResolveLocalTypes(options.LocalTypes))));
    }

    public static double CalculateDistanceKm(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusKm = 6371.0088;
        var latitudeDelta = DegreesToRadians(latitude2 - latitude1);
        var longitudeDelta = DegreesToRadians(longitude2 - longitude1);
        var haversine = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(DegreesToRadians(latitude1))
            * Math.Cos(DegreesToRadians(latitude2))
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusKm * 2 * Math.Asin(Math.Sqrt(Math.Clamp(haversine, 0, 1)));
    }

    private SettlementCandidate PickRandom(IReadOnlyList<SettlementCandidate> candidates) =>
        candidates[randomProvider.Next(candidates.Count)];

    private static SettlementFeature ToFeature(char letter, SettlementCandidate candidate) =>
        new(
            "Feature",
            new SettlementGeometry("Point", [candidate.Longitude, candidate.Latitude]),
            new SettlementProperties(
                candidate.Id,
                candidate.Name,
                candidate.NameAlt,
                letter.ToString(),
                candidate.LocalType,
                candidate.District,
                candidate.County,
                candidate.Country));

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
