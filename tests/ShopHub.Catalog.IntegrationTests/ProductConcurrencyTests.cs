using ShopHub.Catalog.Application.Features.Products;
using ShopHub.Catalog.Application.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Catalog.Domain.Entities;
using ShopHub.Catalog.Infrastructure.Persistence;

namespace ShopHub.Catalog.IntegrationTests;

public sealed class ProductConcurrencyTests
{
    [Fact]
    public async Task StaleUpdatesAndDeactivationCannotOverwriteAnotherEditorsPrice()
    {
        await using var app = BuildApplication();
        await using var first = app.Services.CreateAsyncScope();
        await using var second = app.Services.CreateAsyncScope();
        var db = first.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Database.MigrateAsync();
        var category = new Category { Name = Guid.NewGuid().ToString("N") };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var editor = first.ServiceProvider.GetRequiredService<ProductService>();
        var other = second.ServiceProvider.GetRequiredService<ProductService>();
        var sku = Guid.NewGuid().ToString("N");
        var original = await editor.CreateAsync(new(category.Id, "Monitor", "Test", sku, 100m, null), default);
        var snapshot = await other.GetAsync(original.Id, true, default);
        Assert.Equal(original.RowVersion, snapshot.RowVersion);
        var request = new UpdateProductRequest(category.Id, "Monitor", "Test", sku, 120m, null, true, snapshot.RowVersion);
        var updated = await editor.UpdateAsync(original.Id, request, default);
        Assert.NotEqual(original.RowVersion, updated.RowVersion);

        await Assert.ThrowsAsync<CatalogConflictException>(() =>
            other.UpdateAsync(original.Id, request with { Price = 90m }, default));
        await Assert.ThrowsAsync<CatalogConflictException>(() =>
            other.DeactivateAsync(original.Id, original.RowVersion, default));
        await other.DeactivateAsync(original.Id, updated.RowVersion, default);
        await Assert.ThrowsAsync<CatalogConflictException>(() =>
            editor.UpdateAsync(original.Id, request with { RowVersion = updated.RowVersion, Price = 80m }, default));

        var saved = await other.GetAsync(original.Id, true, default);
        Assert.Equal(120m, saved.Price);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public async Task DuplicateSkuWithDifferentCaseCannotCreateSecondProduct()
    {
        await using var app = BuildApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Database.MigrateAsync();
        var category = new Category { Name = Guid.NewGuid().ToString("N") };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        try
        {
            var service = scope.ServiceProvider.GetRequiredService<ProductService>();
            var sku = "ab" + Guid.NewGuid().ToString("N")[..20];
            var created = await service.CreateAsync(new(category.Id, "Monitor", "Test", sku, 100m, null), default);
            await Assert.ThrowsAsync<CatalogConflictException>(() => service.CreateAsync(
                new(category.Id, "Other", "Test", sku.ToUpperInvariant(), 90m, null), default));
            var saved = await db.Products.AsNoTracking().SingleAsync(x => x.CategoryId == category.Id);
            Assert.Equal(created.Id, saved.Id);
        }
        finally
        {
            await db.Products.Where(x => x.CategoryId == category.Id).ExecuteDeleteAsync();
            await db.Categories.Where(x => x.Id == category.Id).ExecuteDeleteAsync();
        }
    }

    private static WebApplication BuildApplication()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("SHOPHUB_CATALOG_TEST_CONNECTION"));
        if (connection.InitialCatalog != "CatalogTestDb")
            throw new InvalidOperationException("SHOPHUB_CATALOG_TEST_CONNECTION must target CatalogTestDb.");

        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] = connection.ConnectionString;
        builder.AddCatalogPersistence();
        builder.Services.AddScoped<ProductService>();
        return builder.Build();
    }
}
