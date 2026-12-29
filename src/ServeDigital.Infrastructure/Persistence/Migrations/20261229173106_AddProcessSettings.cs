using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProcessSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcessSettings",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    RequireNameCertificateForNameChange = table.Column<bool>(type: "boolean", nullable: false),
                    RequireCertificateBeforeActivation = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessSettings", x => x.Id);
                    table.CheckConstraint("CK_ProcessSettings_Singleton", "\"Id\" = 1");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcessSettings",
                schema: "governance");
        }
    }
}
