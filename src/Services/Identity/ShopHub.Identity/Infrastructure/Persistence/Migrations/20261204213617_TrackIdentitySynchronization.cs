using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopHub.Identity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackIdentitySynchronization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "LastIdentityTokenIssuedAt",
                table: "UserProfiles",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastIdentityTokenIssuedAt",
                table: "UserProfiles");
        }
    }
}
