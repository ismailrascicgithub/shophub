FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Inventory/ShopHub.Inventory/ShopHub.Inventory.csproj src/Services/Inventory/ShopHub.Inventory/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/

COPY src/BuildingBlocks/ShopHub.Contracts/ShopHub.Contracts.csproj src/BuildingBlocks/ShopHub.Contracts/
COPY src/BuildingBlocks/ShopHub.Messaging/ShopHub.Messaging.csproj src/BuildingBlocks/ShopHub.Messaging/

RUN dotnet restore src/Services/Inventory/ShopHub.Inventory/ShopHub.Inventory.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Inventory/ShopHub.Inventory/ src/Services/Inventory/ShopHub.Inventory/

RUN dotnet publish src/Services/Inventory/ShopHub.Inventory/ShopHub.Inventory.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Inventory.dll"]
