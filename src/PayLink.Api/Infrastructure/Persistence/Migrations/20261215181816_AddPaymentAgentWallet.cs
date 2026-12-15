using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentAgentWallet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AgentWalletId",
                table: "Payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_AgentWalletId",
                table: "Payments",
                column: "AgentWalletId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Wallets_AgentWalletId",
                table: "Payments",
                column: "AgentWalletId",
                principalTable: "Wallets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Wallets_AgentWalletId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_AgentWalletId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AgentWalletId",
                table: "Payments");
        }
    }
}
