using ShopHub.Catalog.Infrastructure.Persistence.Products;
using ShopHub.Catalog.Infrastructure.Persistence.Categories;
using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Features.Categories;
using ShopHub.Catalog.Application.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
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
