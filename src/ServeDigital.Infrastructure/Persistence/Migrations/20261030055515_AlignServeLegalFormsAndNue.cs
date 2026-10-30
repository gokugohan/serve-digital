using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignServeLegalFormsAndNue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "NueSequence",
                schema: "registry");

            // Legal forms renamed to SERVE's terms. "Partnership" is not a SERVE legal form; its closest
            // match (two or more owners, limited liability) is the Sociedade por Quotas. Not reversible.
            foreach (var table in new[] { "cases.\"RegistrationCases\"", "registry.\"BusinessRecords\"" })
            {
                migrationBuilder.Sql($"UPDATE {table} SET \"BusinessType\" = 'ForeignBranch' WHERE \"BusinessType\" = 'ForeignCompany';");
                migrationBuilder.Sql($"UPDATE {table} SET \"BusinessType\" = 'LimitedLiabilityCompany' WHERE \"BusinessType\" = 'Partnership';");
            }

            migrationBuilder.Sql(
                "UPDATE documents.\"Documents\" SET \"DocumentType\" = 'ArticlesOfAssociation' WHERE \"DocumentType\" = 'ArticlesOfIncorporation';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE documents.\"Documents\" SET \"DocumentType\" = 'ArticlesOfIncorporation' WHERE \"DocumentType\" = 'ArticlesOfAssociation';");

            foreach (var table in new[] { "cases.\"RegistrationCases\"", "registry.\"BusinessRecords\"" })
                migrationBuilder.Sql($"UPDATE {table} SET \"BusinessType\" = 'ForeignCompany' WHERE \"BusinessType\" = 'ForeignBranch';");

            migrationBuilder.DropSequence(
                name: "NueSequence",
                schema: "registry");
        }
    }
}
