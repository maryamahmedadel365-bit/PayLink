using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations;

public partial class SyncPaymentModel : Migration
{
    // The payment baseline already exists in deployed databases. This migration
    // records its model snapshot so later schema changes can be incremental.
    protected override void Up(MigrationBuilder migrationBuilder)
    {
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
