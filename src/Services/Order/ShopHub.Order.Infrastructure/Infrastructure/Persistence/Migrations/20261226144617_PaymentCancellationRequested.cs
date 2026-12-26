using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopHub.Order.Infrastructure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentCancellationRequested : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PaymentCancellationRequested",
                table: "CheckoutSagas",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentCancellationRequested",
                table: "CheckoutSagas");
        }
    }
}
