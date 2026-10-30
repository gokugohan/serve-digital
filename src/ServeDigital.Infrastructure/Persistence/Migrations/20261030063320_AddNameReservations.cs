using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNameReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "CafSequence",
                schema: "registry");

            migrationBuilder.CreateTable(
                name: "NameReservations",
                schema: "registry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HolderName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CertificateNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConsumedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NameReservations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NameReservations_CaseId",
                schema: "registry",
                table: "NameReservations",
                column: "CaseId");

            migrationBuilder.CreateIndex(
                name: "IX_NameReservations_CertificateNumber",
                schema: "registry",
                table: "NameReservations",
                column: "CertificateNumber",
                unique: true,
                filter: "\"CertificateNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NameReservations_NormalizedName",
                schema: "registry",
                table: "NameReservations",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_NameReservations_RequestedByUserId",
                schema: "registry",
                table: "NameReservations",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_NameReservations_Status",
                schema: "registry",
                table: "NameReservations",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NameReservations",
                schema: "registry");

            migrationBuilder.DropSequence(
                name: "CafSequence",
                schema: "registry");
        }
    }
}
