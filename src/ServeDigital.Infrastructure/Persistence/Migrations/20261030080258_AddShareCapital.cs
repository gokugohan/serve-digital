using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShareCapital : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ShareCapital",
                schema: "cases",
                table: "RegistrationCases",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CapitalContribution",
                schema: "cases",
                table: "CaseProposedPeople",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CapitalContribution",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ShareCapital",
                schema: "registry",
                table: "BusinessRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShareCapital",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "CapitalContribution",
                schema: "cases",
                table: "CaseProposedPeople");

            migrationBuilder.DropColumn(
                name: "CapitalContribution",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "ShareCapital",
                schema: "registry",
                table: "BusinessRecords");
        }
    }
}
