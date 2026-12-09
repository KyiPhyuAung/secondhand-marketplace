# Nexora | Secondhand Marketplace

ASP.NET Core MVC (.NET 10), Entity Framework Core and PostgreSQL.
Current source snapshot: R9.9.7 Seller Studio.

## Local setup

Install .NET 10 SDK and PostgreSQL. Set a local database connection string
using .NET User Secrets (do not commit passwords):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'YOUR_LOCAL_CONNECTION_STRING' --project Marketplace.Web/Marketplace.Web.csproj
dotnet build Marketplace.Web/Marketplace.Web.csproj
# Install matching dotnet-ef 10.x if not already available.
dotnet ef database update --project Marketplace.Web/Marketplace.Web.csproj
dotnet run --project Marketplace.Web/Marketplace.Web.csproj --no-launch-profile --urls http://localhost:5296
```

Use a development database for setup. Existing databases should be backed up
before applying migrations. Optional admin and push credentials belong in
User Secrets or environment variables, not in this repository.

Database records, uploads, private configuration and runtime files are
not part of this repository. Static application artwork is included.