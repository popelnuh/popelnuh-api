using PopelnuhApi.Settlements;

namespace PopelnuhApi.Tests;

public class SettlementAlphabetServiceTests
{
    [Fact]
    public void CalculateDistanceKm_ReturnsHaversineDistance()
    {
        var distance = SettlementAlphabetService.CalculateDistanceKm(
            51.5074, -0.1278,
            48.8566, 2.3522);

        Assert.InRange(distance, 342.5, 344.5);
    }

    [Fact]
    public void MostConstrainedFirst_OrdersLettersByCandidateCount()
    {
        var strategy = new MostConstrainedFirstSelectionStrategy();

        var result = strategy.OrderLetters(new Dictionary<char, int>
        {
            ['A'] = 5,
            ['Q'] = 1,
            ['J'] = 2,
            ['Z'] = 1,
            ['V'] = 3
        });

        Assert.Equal(['Q', 'Z', 'J', 'V', 'A'], result);
    }

    [Fact]
    public void Select_EnforcesMinimumDistanceWhenCandidatesMeetThreshold()
    {
        var service = CreateService();
        var candidates = new[]
        {
            Candidate("A", "Aldwick", 0, 0),
            Candidate("B", "Bristol", 0, 2)
        };

        var result = service.Select(candidates, new SettlementQueryOptions { MinDistanceKm = 100 });
        var first = result.Features[0].Geometry.Coordinates;
        var second = result.Features[1].Geometry.Coordinates;

        Assert.True(SettlementAlphabetService.CalculateDistanceKm(first[1], first[0], second[1], second[0]) >= 100);
        Assert.Empty(result.Metadata!.RelaxedLetters);
    }

    [Fact]
    public void Select_FallsBackAndRecordsLetterWhenDistanceCannotBeMet()
    {
        var service = CreateService();
        var candidates = new[]
        {
            Candidate("A", "Aldwick", 0, 0),
            Candidate("B", "Bristol", 0, 0)
        };

        var result = service.Select(candidates, new SettlementQueryOptions { MinDistanceKm = 10 });

        Assert.Equal(2, result.Count);
        Assert.Equal(["B"], result.Metadata!.RelaxedLetters);
    }

    [Fact]
    public void Select_UsesContainsXCandidateWhenNoSettlementStartsWithX()
    {
        var service = CreateService();
        var result = service.Select(
            [Candidate("O", "Oxford", 51.752, -1.257)],
            new SettlementQueryOptions { IncludeContainsXQuery = true });

        Assert.Contains(result.Features, feature => feature.Properties.Letter == "X"
            && feature.Properties.Name == "Oxford");
        Assert.True(result.Metadata!.IncludeContainsX);
    }

    [Fact]
    public void ForQuery_ComposesParameterizedCountryAndLocalTypeSpecifications()
    {
        var specification = SettlementSpecifications.ForQuery(new SettlementQueryOptions
        {
            Country = "England",
            LocalTypes = ["Town", "Village"],
            IncludeContainsXQuery = true
        });

        Assert.Contains("country = @Country", specification.ToSql());
        Assert.Contains("UPPER(name) LIKE @ContainsXPattern", specification.ToSql());
        Assert.Contains("local_type IN (@LocalType0, @LocalType1)", specification.ToSql());
        Assert.Equal(
            ["%X%", "England", "Town", "Village"],
            specification.Parameters.Select(parameter => parameter.Value));

        var defaultTypesSpecification = SettlementSpecifications.ForQuery(
            new SettlementQueryOptions { LocalTypes = [] });
        Assert.Equal(
            ["City", "Town", "Village"],
            defaultTypesSpecification.Parameters.Select(parameter => parameter.Value));
    }

    private static SettlementAlphabetService CreateService() =>
        new(new MostConstrainedFirstSelectionStrategy(), new FirstRandomProvider());

    private static SettlementCandidate Candidate(string letter, string name, double latitude, double longitude) =>
        new(letter, name, null, letter, "Town", null, null, "England", latitude, longitude);

    private sealed class FirstRandomProvider : IRandomProvider
    {
        public int Next(int maxValue) => 0;
    }
}
