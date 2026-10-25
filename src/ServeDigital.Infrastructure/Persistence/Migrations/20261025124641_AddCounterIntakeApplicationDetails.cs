using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCounterIntakeApplicationDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AddressAdministrativePost",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressMunicipality",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressStreet",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressSuco",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantCapacity",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantEmail",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantFullName",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantIdNumber",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantIdType",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantPhone",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IntakeChannel",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Online");

            migrationBuilder.AddColumn<string>(
                name: "AddressAdministrativePost",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressMunicipality",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressStreet",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressSuco",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CaseProposedActivities",
                schema: "cases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseProposedActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaseProposedActivities_RegistrationCases_CaseId",
                        column: x => x.CaseId,
                        principalSchema: "cases",
                        principalTable: "RegistrationCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CaseProposedPeople",
                schema: "cases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IdentificationNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Role = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Nationality = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseProposedPeople", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaseProposedPeople_RegistrationCases_CaseId",
                        column: x => x.CaseId,
                        principalSchema: "cases",
                        principalTable: "RegistrationCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaseProposedActivities_CaseId",
                schema: "cases",
                table: "CaseProposedActivities",
                column: "CaseId");

            migrationBuilder.CreateIndex(
                name: "IX_CaseProposedPeople_CaseId",
                schema: "cases",
                table: "CaseProposedPeople",
                column: "CaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaseProposedActivities",
                schema: "cases");

            migrationBuilder.DropTable(
                name: "CaseProposedPeople",
                schema: "cases");

            migrationBuilder.DropColumn(
                name: "AddressAdministrativePost",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "AddressMunicipality",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "AddressStreet",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "AddressSuco",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantCapacity",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantEmail",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantFullName",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantIdNumber",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantIdType",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantPhone",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "IntakeChannel",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "AddressAdministrativePost",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "AddressMunicipality",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "AddressStreet",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "AddressSuco",
                schema: "registry",
                table: "BusinessRecords");
        }
    }
}
