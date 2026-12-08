FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Persistence/ShopHub.Persistence.csproj src/BuildingBlocks/ShopHub.Persistence/

COPY src/Services/Payment/ShopHub.Payment/ShopHub.Payment.csproj src/Services/Payment/ShopHub.Payment/
COPY src/Services/Payment/ShopHub.Payment.Domain/ShopHub.Payment.Domain.csproj src/Services/Payment/ShopHub.Payment.Domain/
COPY src/Services/Payment/ShopHub.Payment.Application/ShopHub.Payment.Application.csproj src/Services/Payment/ShopHub.Payment.Application/
COPY src/Services/Payment/ShopHub.Payment.Infrastructure/ShopHub.Payment.Infrastructure.csproj src/Services/Payment/ShopHub.Payment.Infrastructure/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/

COPY src/BuildingBlocks/ShopHub.Contracts/ShopHub.Contracts.csproj src/BuildingBlocks/ShopHub.Contracts/
COPY src/BuildingBlocks/ShopHub.Messaging/ShopHub.Messaging.csproj src/BuildingBlocks/ShopHub.Messaging/

RUN dotnet restore src/Services/Payment/ShopHub.Payment/ShopHub.Payment.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Payment/ src/Services/Payment/

RUN dotnet publish src/Services/Payment/ShopHub.Payment/ShopHub.Payment.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Payment.dll"]
