using ShopHub.Inventory.Application.Features.Stock;
using ShopHub.Inventory.Application.Features.Reservations;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Persistence.Extensions;

namespace ShopHub.Inventory.Infrastructure.Persistence;

public static class InventoryPersistenceExtensions
{
    public static void AddInventoryPersistence(this WebApplicationBuilder builder)
    {
        builder.AddSqlServerPersistence<InventoryDbContext>(enableRetryOnFailure: false);
        builder.Services.AddScoped<IStockStore, InventoryStore>();
        builder.Services.AddScoped<IReservationStore, InventoryStore>();
    }
}
