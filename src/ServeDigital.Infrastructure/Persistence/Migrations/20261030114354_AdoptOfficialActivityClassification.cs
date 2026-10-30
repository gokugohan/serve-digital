using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdoptOfficialActivityClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SectionCode",
                schema: "registry",
                table: "EconomicActivities",
                type: "character varying(1)",
                maxLength: 1,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SectionName",
                schema: "registry",
                table: "EconomicActivities",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            // The catalog becomes the decree's classification: insert its classes, or give an
            // existing row with the same code the official name and section.
            migrationBuilder.Sql($"""
                INSERT INTO registry."EconomicActivities"
                    ("Id", "Code", "Name", "SectionCode", "SectionName", "IsActive",
                     "RequiresSectorLicence", "RiskLevel", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT v.id::uuid, v.code, v.name, v.section_code, v.section_name, true,
                       false, 'Unclassified', now(), now()
                FROM (VALUES
                {OfficialClasses}
                ) AS v(id, code, name, section_code, section_name)
                ON CONFLICT ("Code") DO UPDATE SET
                    "Name" = EXCLUDED."Name",
                    "SectionCode" = EXCLUDED."SectionCode",
                    "SectionName" = EXCLUDED."SectionName",
                    "IsActive" = true,
                    "UpdatedAtUtc" = now();
                """);

            // Earlier placeholder codes that are not classes of the decree, moved to the official class.
            // 5610 "Restaurant and café" -> 5611 "Restaurantes tipo tradicional".
            migrationBuilder.Sql("""
                WITH remap(legacy, official) AS (VALUES ('5610', '5611')),
                     ids AS (
                         SELECT l."Id" AS legacy_id, o."Id" AS official_id
                         FROM remap
                         JOIN registry."EconomicActivities" l ON l."Code" = remap.legacy
                         JOIN registry."EconomicActivities" o ON o."Code" = remap.official)
                UPDATE registry."BusinessActivities" b SET "EconomicActivityId" = ids.official_id
                FROM ids WHERE b."EconomicActivityId" = ids.legacy_id;

                WITH remap(legacy, official) AS (VALUES ('5610', '5611')),
                     ids AS (
                         SELECT l."Id" AS legacy_id, o."Id" AS official_id
                         FROM remap
                         JOIN registry."EconomicActivities" l ON l."Code" = remap.legacy
                         JOIN registry."EconomicActivities" o ON o."Code" = remap.official)
                UPDATE cases."CaseProposedActivities" c SET "EconomicActivityId" = ids.official_id
                FROM ids WHERE c."EconomicActivityId" = ids.legacy_id;
                """);

            // Recorded activities copy the catalog's code and name; bring them in line with the decree
            migrationBuilder.Sql("""
                UPDATE registry."BusinessActivities" b SET "ActivityCode" = a."Code", "Description" = a."Name"
                FROM registry."EconomicActivities" a
                WHERE b."EconomicActivityId" = a."Id" AND a."SectionCode" <> '';

                UPDATE cases."CaseProposedActivities" c SET "ActivityCode" = a."Code", "Description" = a."Name"
                FROM registry."EconomicActivities" a
                WHERE c."EconomicActivityId" = a."Id" AND a."SectionCode" <> '';
                """);

            // Anything left that is not a class of the decree goes: deleted when nothing uses it,
            // otherwise retired so existing records keep their reference.
            migrationBuilder.Sql("""
                DELETE FROM registry."EconomicActivities" a
                WHERE a."SectionCode" = ''
                  AND NOT EXISTS (SELECT 1 FROM registry."BusinessActivities" b WHERE b."EconomicActivityId" = a."Id")
                  AND NOT EXISTS (SELECT 1 FROM cases."CaseProposedActivities" c WHERE c."EconomicActivityId" = a."Id");

                UPDATE registry."EconomicActivities" SET "IsActive" = false, "UpdatedAtUtc" = now()
                WHERE "SectionCode" = '' AND "IsActive";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_EconomicActivities_SectionCode",
                schema: "registry",
                table: "EconomicActivities",
                column: "SectionCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The seeded classes and the remapped activities stay; only the section columns go
            migrationBuilder.DropIndex(
                name: "IX_EconomicActivities_SectionCode",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropColumn(
                name: "SectionCode",
                schema: "registry",
                table: "EconomicActivities");

            migrationBuilder.DropColumn(
                name: "SectionName",
                schema: "registry",
                table: "EconomicActivities");
        }
    }
}
