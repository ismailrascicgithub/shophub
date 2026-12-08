using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopHub.Order.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackStockCommitRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AutomaticStockCommitAttempts",
                table: "CheckoutSagas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastStockCommitAttemptAt",
                table: "CheckoutSagas",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutomaticStockCommitAttempts",
                table: "CheckoutSagas");

            migrationBuilder.DropColumn(
                name: "LastStockCommitAttemptAt",
                table: "CheckoutSagas");
        }
    }
}
