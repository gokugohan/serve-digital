using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTinVerificationAndLicensing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LicensingAuthority",
                schema: "registry",
                table: "EconomicActivities",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresSectorLicence",
                schema: "registry",
                table: "EconomicActivities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RiskLevel",
                schema: "registry",
                table: "EconomicActivities",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Unclassified");

            migrationBuilder.AddColumn<string>(
                name: "TaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRecords_TaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRecords",
                column: "TaxIdentificationNumber",
                unique: true,
                filter: "\"TaxIdentificationNumber\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BusinessRecords_TaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "LicensingAuthority",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropColumn(
                name: "RequiresSectorLicence",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropColumn(
                name: "RiskLevel",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropColumn(
                name: "TaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRecords");
        }
    }
}
