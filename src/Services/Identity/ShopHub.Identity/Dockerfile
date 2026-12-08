FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Identity/ShopHub.Identity/ShopHub.Identity.csproj src/Services/Identity/ShopHub.Identity/
COPY src/Services/Identity/ShopHub.Identity.Domain/ShopHub.Identity.Domain.csproj src/Services/Identity/ShopHub.Identity.Domain/
COPY src/Services/Identity/ShopHub.Identity.Application/ShopHub.Identity.Application.csproj src/Services/Identity/ShopHub.Identity.Application/
COPY src/Services/Identity/ShopHub.Identity.Infrastructure/ShopHub.Identity.Infrastructure.csproj src/Services/Identity/ShopHub.Identity.Infrastructure/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/
RUN dotnet restore src/Services/Identity/ShopHub.Identity/ShopHub.Identity.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Identity/ src/Services/Identity/

RUN dotnet publish src/Services/Identity/ShopHub.Identity/ShopHub.Identity.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Identity.dll"]
