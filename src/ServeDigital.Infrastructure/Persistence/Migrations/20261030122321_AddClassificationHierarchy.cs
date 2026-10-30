using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassificationHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GroupCode",
                schema: "registry",
                table: "EconomicActivities",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ClassificationHeadings",
                schema: "registry",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Level = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ParentCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassificationHeadings", x => x.Code);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassificationHeadings_ParentCode",
                schema: "registry",
                table: "ClassificationHeadings",
                column: "ParentCode");

            migrationBuilder.Sql($"""
                INSERT INTO registry."ClassificationHeadings" ("Code", "Level", "Name", "ParentCode")
                VALUES
                {OfficialHeadings};
                """);

            // A class's code begins with its group's: 5611 belongs to group 561
            migrationBuilder.Sql("""
                UPDATE registry."EconomicActivities" SET "GroupCode" = left("Code", 3) WHERE "SectionCode" <> '';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_EconomicActivities_GroupCode",
                schema: "registry",
                table: "EconomicActivities",
                column: "GroupCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EconomicActivities_GroupCode",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropTable(
                name: "ClassificationHeadings",
                schema: "registry");

            migrationBuilder.DropColumn(
                name: "GroupCode",
                schema: "registry",
                table: "EconomicActivities");
        }
    }
}
