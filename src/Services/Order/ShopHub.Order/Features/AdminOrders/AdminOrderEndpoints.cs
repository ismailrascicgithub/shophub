using ShopHub.Common.Authentication;

namespace ShopHub.Order.Features.AdminOrders;

public static class AdminOrderEndpoints
{
    public static WebApplication MapAdminOrderEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/admin/orders")
            .WithTags("Admin Orders")
            .RequireAuthorization(ShopHubPolicies.Admin);

        group.MapGetAdminOrders();
        group.MapGetAdminOrderDetails();
        group.MapRetryStockCommit();

        return app;
    }
}
