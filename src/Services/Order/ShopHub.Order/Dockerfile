FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Order/ShopHub.Order/ShopHub.Order.csproj src/Services/Order/ShopHub.Order/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/

COPY src/BuildingBlocks/ShopHub.Contracts/ShopHub.Contracts.csproj src/BuildingBlocks/ShopHub.Contracts/
COPY src/BuildingBlocks/ShopHub.Messaging/ShopHub.Messaging.csproj src/BuildingBlocks/ShopHub.Messaging/

COPY src/Services/Order/ShopHub.Order.Application/ShopHub.Order.Application.csproj src/Services/Order/ShopHub.Order.Application/
COPY src/Services/Order/ShopHub.Order.Domain/ShopHub.Order.Domain.csproj src/Services/Order/ShopHub.Order.Domain/
COPY src/Services/Order/ShopHub.Order.Infrastructure/ShopHub.Order.Infrastructure.csproj src/Services/Order/ShopHub.Order.Infrastructure/

RUN dotnet restore src/Services/Order/ShopHub.Order/ShopHub.Order.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Order/ src/Services/Order/

RUN dotnet publish src/Services/Order/ShopHub.Order/ShopHub.Order.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Order.dll"]
