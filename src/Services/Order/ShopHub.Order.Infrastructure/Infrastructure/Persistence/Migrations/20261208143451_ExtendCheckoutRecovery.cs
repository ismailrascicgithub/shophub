using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopHub.Order.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExtendCheckoutRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "LastStockCommitAttemptAt",
                table: "CheckoutSagas",
                newName: "LastRecoveryAttemptAt");

            migrationBuilder.RenameColumn(
                name: "AutomaticStockCommitAttempts",
                table: "CheckoutSagas",
                newName: "AutomaticRecoveryAttempts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "LastRecoveryAttemptAt",
                table: "CheckoutSagas",
                newName: "LastStockCommitAttemptAt");

            migrationBuilder.RenameColumn(
                name: "AutomaticRecoveryAttempts",
                table: "CheckoutSagas",
                newName: "AutomaticStockCommitAttempts");
        }
    }
}
