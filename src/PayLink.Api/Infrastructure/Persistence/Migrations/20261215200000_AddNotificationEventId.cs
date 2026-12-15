using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PayLink.Api.Infrastructure.Persistence;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("20261215200000_AddNotificationEventId")]
public partial class AddNotificationEventId : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "EventId",
            table: "Notifications",
            type: "uuid",
            nullable: true);

        migrationBuilder.Sql(
            "UPDATE \"Notifications\" SET \"EventId\" = md5(random()::text || clock_timestamp()::text)::uuid WHERE \"EventId\" IS NULL;");

        migrationBuilder.AlterColumn<Guid>(
            name: "EventId",
            table: "Notifications",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_EventId_Channel",
            table: "Notifications",
            columns: new[] { "EventId", "Channel" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Notifications_EventId_Channel",
            table: "Notifications");

        migrationBuilder.DropColumn(
            name: "EventId",
            table: "Notifications");
    }
}
