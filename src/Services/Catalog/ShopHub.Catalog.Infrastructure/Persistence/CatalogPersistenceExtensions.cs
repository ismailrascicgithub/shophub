using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Catalog.Contracts;
using ShopHub.Catalog.Features.Categories;
using ShopHub.Catalog.Features.Products;
using ShopHub.Persistence.Extensions;

namespace ShopHub.Catalog.Infrastructure.Persistence;

public static class CatalogPersistenceExtensions
{
    public static void AddCatalogPersistence(this WebApplicationBuilder builder)
    {
        builder.AddSqlServerPersistence<CatalogDbContext>();
        builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
        builder.Services.AddScoped<IProductRepository, ProductRepository>();
        builder.Services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
    }
}
