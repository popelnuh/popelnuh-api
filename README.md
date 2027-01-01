# popelnuh-api

[![Deploy](https://github.com/popelnuh/popelnuh-api/actions/workflows/main_popelnuh-api.yml/badge.svg?branch=main)](https://github.com/popelnuh/popelnuh-api/actions/workflows/main_popelnuh-api.yml)
[![API tests](https://github.com/popelnuh/popelnuh-api/actions/workflows/api-tests.yml/badge.svg?branch=main)](https://github.com/popelnuh/popelnuh-api/actions/workflows/api-tests.yml)
[![k6 performance](https://github.com/popelnuh/popelnuh-api/actions/workflows/performance-tests.yml/badge.svg?branch=main)](https://github.com/popelnuh/popelnuh-api/actions/workflows/performance-tests.yml)

A .NET 10 ASP.NET Core Minimal API that serves Popelnuh dataset catalogue metadata and UK settlement data. It is deployed to the `popelnuh-api` Azure App Service; settlement queries use Azure SQL, while the dataset catalogue is currently held in memory.

## API

| Method and route | Description |
| --- | --- |
| `GET /health` | ASP.NET Core health check. |
| `GET /api/datasets?category=travel` | List dataset summaries, optionally filtered by category. |
| `GET /api/datasets/{slug}` | Get a dataset summary by slug; returns `404` when it is not found. |
| `GET /api/settlements/alphabet` | Return a GeoJSON FeatureCollection with one selected settlement for each available letter. |

The settlements endpoint accepts optional `minDistanceKm` (0–200, default `0`), `includeContainsX` (default `false`), `country`, and `localTypes` query parameters. If a database timeout occurs, it responds with `503` and a retry message. OpenAPI is available at `/openapi/v1.json` in Development.

## Run locally

Install the .NET 10 SDK, then configure the Azure SQL connection string needed by the settlements endpoint in .NET user secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:UkPlaces" "<Azure SQL connection string>" --project PopelnuhApi.csproj
dotnet run --project PopelnuhApi.csproj --launch-profile http
```

The HTTP launch profile listens at `http://localhost:5108`. The connection string is not stored in the repository. Check `GET /health` or call an API route to confirm the service is running.

## Tests and deployment

- **API tests** (`api-tests.yml`) builds the solution and runs functional tests against a local API instance on pushes to `main`, on its daily schedule, or manually.
- **k6 performance** (`performance-tests.yml`) warms the deployed App Service and runs a short dataset-list smoke load on pushes to `main`, weekly, or manually. Set the repository Actions variable `API_BASE_URL` to override the configured service URL.
- **Deployment** (`main_popelnuh-api.yml`) builds, runs the API unit tests, publishes, and deploys to the production slot of the Azure Web App on pushes to `main` or manually.

To run the unit tests locally:

```sh
dotnet test PopelnuhApi.Tests/PopelnuhApi.Tests.csproj --configuration Release
```

## Design patterns

Minimal API route groups keep HTTP routing separate from service logic. Dependency injection supplies repository interfaces and the settlement service. Dataset metadata uses an in-memory repository; settlements use a SQL repository with composable specifications that build parameterized filters. `SettlementAlphabetService` applies an injected selection strategy (most-constrained letter first) and random provider to choose results.
