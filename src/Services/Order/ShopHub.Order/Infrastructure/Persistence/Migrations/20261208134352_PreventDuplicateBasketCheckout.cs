using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopHub.Order.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreventDuplicateBasketCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BasketVersion",
                table: "Orders",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_BasketVersion",
                table: "Orders",
                columns: new[] { "UserId", "BasketVersion" },
                unique: true,
                filter: "[BasketVersion] IS NOT NULL AND [Status] <> 'Cancelled'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId_BasketVersion",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "BasketVersion",
                table: "Orders");
        }
    }
}
