using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExtendedRegistryAndServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChangeReason",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpirationDateUtc",
                schema: "registry",
                table: "BusinessRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastRenewedAtUtc",
                schema: "registry",
                table: "BusinessRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BusinessActivities",
                schema: "registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BusinessRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessActivities_BusinessRecords_BusinessRecordId",
                        column: x => x.BusinessRecordId,
                        principalSchema: "registry",
                        principalTable: "BusinessRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BusinessRepresentatives",
                schema: "registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BusinessRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IdentificationNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Role = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AppointedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessRepresentatives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessRepresentatives_BusinessRecords_BusinessRecordId",
                        column: x => x.BusinessRecordId,
                        principalSchema: "registry",
                        principalTable: "BusinessRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRecords_ExpirationDateUtc",
                schema: "registry",
                table: "BusinessRecords",
                column: "ExpirationDateUtc");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessActivities_BusinessRecordId",
                schema: "registry",
                table: "BusinessActivities",
                column: "BusinessRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessActivities_BusinessRecordId_ActivityCode",
                schema: "registry",
                table: "BusinessActivities",
                columns: new[] { "BusinessRecordId", "ActivityCode" });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRepresentatives_BusinessRecordId",
                schema: "registry",
                table: "BusinessRepresentatives",
                column: "BusinessRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessRepresentatives_IdentificationNumber",
                schema: "registry",
                table: "BusinessRepresentatives",
                column: "IdentificationNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessActivities",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "BusinessRepresentatives",
                schema: "registry");

            migrationBuilder.DropIndex(
                name: "IX_BusinessRecords_ExpirationDateUtc",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "ChangeReason",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ExpirationDateUtc",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "LastRenewedAtUtc",
                schema: "registry",
                table: "BusinessRecords");
        }
    }
}
