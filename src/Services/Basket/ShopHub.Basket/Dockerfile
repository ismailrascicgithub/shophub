FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Basket/ShopHub.Basket/ShopHub.Basket.csproj src/Services/Basket/ShopHub.Basket/
COPY src/Services/Basket/ShopHub.Basket.Domain/ShopHub.Basket.Domain.csproj src/Services/Basket/ShopHub.Basket.Domain/
COPY src/Services/Basket/ShopHub.Basket.Application/ShopHub.Basket.Application.csproj src/Services/Basket/ShopHub.Basket.Application/
COPY src/Services/Basket/ShopHub.Basket.Infrastructure/ShopHub.Basket.Infrastructure.csproj src/Services/Basket/ShopHub.Basket.Infrastructure/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/

COPY src/BuildingBlocks/ShopHub.Contracts/ShopHub.Contracts.csproj src/BuildingBlocks/ShopHub.Contracts/
COPY src/BuildingBlocks/ShopHub.Messaging/ShopHub.Messaging.csproj src/BuildingBlocks/ShopHub.Messaging/

RUN dotnet restore src/Services/Basket/ShopHub.Basket/ShopHub.Basket.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Basket/ src/Services/Basket/

RUN dotnet publish src/Services/Basket/ShopHub.Basket/ShopHub.Basket.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Basket.dll"]
