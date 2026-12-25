# popelnuh-api

To run the settlements endpoint locally, set the Azure SQL connection string
in user secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:UkPlaces" "<Azure SQL connection string>"
```

The endpoint is `GET /api/settlements/alphabet`.