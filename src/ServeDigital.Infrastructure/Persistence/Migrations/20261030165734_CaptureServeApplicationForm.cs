using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServeDigital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CaptureServeApplicationForm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ApplicantDateOfBirth",
                schema: "cases",
                table: "RegistrationCases",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantNationality",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantPreferredLanguage",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantResidentialAddress",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessEmail",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessExistingTin",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessObjectClauseArticle",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessOrigin",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessPhone",
                schema: "cases",
                table: "RegistrationCases",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CivilStatus",
                schema: "cases",
                table: "CaseProposedPeople",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentificationType",
                schema: "cases",
                table: "CaseProposedPeople",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalTaxIdentificationNumber",
                schema: "cases",
                table: "CaseProposedPeople",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                schema: "cases",
                table: "CaseProposedPeople",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CivilStatus",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentificationType",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nationality",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalTaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                schema: "registry",
                table: "BusinessRepresentatives",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Origin",
                schema: "registry",
                table: "BusinessRecords",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Approvals used to keep a representative's nationality in Notes as "Nationality: X"
            migrationBuilder.Sql("""
                UPDATE registry."BusinessRepresentatives"
                SET "Nationality" = left(substring("Notes" from 14), 100), "Notes" = NULL
                WHERE "Notes" ~ '^Nationality: [^;]+$';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE registry."BusinessRepresentatives"
                SET "Notes" = 'Nationality: ' || "Nationality"
                WHERE "Nationality" IS NOT NULL AND "Notes" IS NULL;
                """);

            migrationBuilder.DropColumn(
                name: "ApplicantDateOfBirth",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantNationality",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantPreferredLanguage",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "ApplicantResidentialAddress",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "BusinessEmail",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "BusinessExistingTin",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "BusinessObjectClauseArticle",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "BusinessOrigin",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "BusinessPhone",
                schema: "cases",
                table: "RegistrationCases");

            migrationBuilder.DropColumn(
                name: "CivilStatus",
                schema: "cases",
                table: "CaseProposedPeople");

            migrationBuilder.DropColumn(
                name: "IdentificationType",
                schema: "cases",
                table: "CaseProposedPeople");

            migrationBuilder.DropColumn(
                name: "PersonalTaxIdentificationNumber",
                schema: "cases",
                table: "CaseProposedPeople");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                schema: "cases",
                table: "CaseProposedPeople");

            migrationBuilder.DropColumn(
                name: "CivilStatus",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "IdentificationType",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "Nationality",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "PersonalTaxIdentificationNumber",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                schema: "registry",
                table: "BusinessRepresentatives");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                schema: "registry",
                table: "BusinessRecords");

            migrationBuilder.DropColumn(
                name: "Origin",
                schema: "registry",
                table: "BusinessRecords");
        }
    }
}
