using PopelnuhApi.Datasets;

var builder = WebApplication.CreateBuilder(args);

const string PortfolioCorsPolicy = "PortfolioCors";

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IDatasetRepository, InMemoryDatasetRepository>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(PortfolioCorsPolicy, policy =>
    {
        policy.WithOrigins(
                "https://www.popelnuh.com",
                "https://popelnuh.com",
                "http://localhost:4321"
            )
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

app.Run();

public partial class Program { }