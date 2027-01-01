using PopelnuhApi.Datasets;
using PopelnuhApi.Settlements;

var builder = WebApplication.CreateBuilder(args);

const string PortfolioCorsPolicy = "PortfolioCors";

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IDatasetRepository, InMemoryDatasetRepository>();
builder.Services.AddSingleton<IRandomProvider, SharedRandomProvider>();
builder.Services.AddSingleton<ISettlementSelectionStrategy, MostConstrainedFirstSelectionStrategy>();
builder.Services.AddSingleton<SettlementAlphabetService>();
builder.Services.AddScoped<ISettlementRepository>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("UkPlaces");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "The connection string 'UkPlaces' is missing. Set ConnectionStrings:UkPlaces in user secrets or configuration.");
    }

    return new SqlSettlementRepository(connectionString);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy(PortfolioCorsPolicy, policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                origin.Equals("https://www.popelnuh.com", StringComparison.OrdinalIgnoreCase)
                || origin.Equals("https://popelnuh.com", StringComparison.OrdinalIgnoreCase)
                || origin.Equals("https://popelnuh.github.io", StringComparison.OrdinalIgnoreCase)
                || Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                    && uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
                    && uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors(PortfolioCorsPolicy);

app.MapHealthChecks("/health");
app.MapDatasetEndpoints();
app.MapSettlementEndpoints();

app.Run();

public partial class Program { }