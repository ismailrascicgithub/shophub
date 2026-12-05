FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Directory.Build.props .
COPY Directory.Packages.props .
COPY global.json .

COPY src/BuildingBlocks/ShopHub.Common/ShopHub.Common.csproj \
     src/BuildingBlocks/ShopHub.Common/

COPY src/Gateway/ShopHub.Gateway/ShopHub.Gateway.csproj \
     src/Gateway/ShopHub.Gateway/

COPY src/BuildingBlocks/ShopHub.Observability/ShopHub.Observability.csproj src/BuildingBlocks/ShopHub.Observability/
RUN dotnet restore \
    src/Gateway/ShopHub.Gateway/ShopHub.Gateway.csproj

COPY src/BuildingBlocks/ShopHub.Common/ \
     src/BuildingBlocks/ShopHub.Common/

COPY src/BuildingBlocks/ShopHub.Observability/ \
    src/BuildingBlocks/ShopHub.Observability/

COPY src/Gateway/ShopHub.Gateway/ \
     src/Gateway/ShopHub.Gateway/

RUN dotnet publish \
    src/Gateway/ShopHub.Gateway/ShopHub.Gateway.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "ShopHub.Gateway.dll"]