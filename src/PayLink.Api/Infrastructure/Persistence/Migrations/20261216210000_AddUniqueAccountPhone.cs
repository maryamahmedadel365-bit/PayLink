using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using PayLink.Api.Infrastructure.Persistence;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("20261216210000_AddUniqueAccountPhone")]
public partial class AddUniqueAccountPhone : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Users_Phone",
            table: "Users",
            column: "Phone",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Users_Phone",
            table: "Users");
    }
}
