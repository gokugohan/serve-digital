using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRegisterChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CaseProposedRemovals",
                schema: "cases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseProposedRemovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaseProposedRemovals_RegistrationCases_CaseId",
                        column: x => x.CaseId,
                        principalSchema: "cases",
                        principalTable: "RegistrationCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaseProposedRemovals_CaseId",
                schema: "cases",
                table: "CaseProposedRemovals",
                column: "CaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaseProposedRemovals",
                schema: "cases");
        }
    }
}
