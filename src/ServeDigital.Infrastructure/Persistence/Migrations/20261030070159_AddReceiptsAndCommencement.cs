using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiptsAndCommencement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "ReceiptSequence",
                schema: "registry");

            migrationBuilder.AddColumn<DateTime>(
                name: "CollectionDueAtUtc",
                schema: "cases",
                table: "RegistrationCases",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNumber",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CommencementDeclaredAtUtc",
                schema: "registry",
                table: "BusinessRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CommencementDeclaredBy",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationCases_ReceiptNumber",
                schema: "cases",
                table: "RegistrationCases",
                column: "ReceiptNumber",
                unique: true,
                filter: "\"ReceiptNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RegistrationCases_ReceiptNumber",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "CollectionDueAtUtc",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ReceiptNumber",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "CommencementDeclaredAtUtc",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "CommencementDeclaredBy",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropSequence(
                name: "ReceiptSequence",
                schema: "registry");
        }
    }
}
