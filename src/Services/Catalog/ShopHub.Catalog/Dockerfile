FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Catalog/ShopHub.Catalog/ShopHub.Catalog.csproj src/Services/Catalog/ShopHub.Catalog/
COPY src/Services/Catalog/ShopHub.Catalog.Domain/ShopHub.Catalog.Domain.csproj src/Services/Catalog/ShopHub.Catalog.Domain/
COPY src/Services/Catalog/ShopHub.Catalog.Application/ShopHub.Catalog.Application.csproj src/Services/Catalog/ShopHub.Catalog.Application/
COPY src/Services/Catalog/ShopHub.Catalog.Infrastructure/ShopHub.Catalog.Infrastructure.csproj src/Services/Catalog/ShopHub.Catalog.Infrastructure/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/
RUN dotnet restore src/Services/Catalog/ShopHub.Catalog/ShopHub.Catalog.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Catalog/ src/Services/Catalog/

RUN dotnet publish src/Services/Catalog/ShopHub.Catalog/ShopHub.Catalog.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Catalog.dll"]
