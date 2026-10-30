using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEconomicActivityCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EconomicActivityId",
                schema: "cases",
                table: "CaseProposedActivities",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "EconomicActivityId",
                schema: "registry",
                table: "BusinessActivities",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "EconomicActivities",
                schema: "registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EconomicActivities", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EconomicActivities_Code",
                schema: "registry",
                table: "EconomicActivities",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EconomicActivities_IsActive",
                schema: "registry",
                table: "EconomicActivities",
                column: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EconomicActivities",
                schema: "registry");

            migrationBuilder.DropColumn(
                name: "EconomicActivityId",
                schema: "cases",
                table: "CaseProposedActivities");

            migrationBuilder.DropColumn(
                name: "EconomicActivityId",
                schema: "registry",
                table: "BusinessActivities");
        }
    }
}
