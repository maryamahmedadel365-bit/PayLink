using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncNotificationModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Notifications_AccountId",
                table: "Notifications",
                column: "AccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_AccountId",
                table: "Notifications");
        }
    }
}
