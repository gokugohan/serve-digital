using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Infrastructure.Audit;
using ServeDigital.Infrastructure.Documents;
using ServeDigital.Infrastructure.Identity;
using ServeDigital.Infrastructure.Jobs;
using ServeDigital.Infrastructure.Notifications;
using ServeDigital.Infrastructure.Persistence;
using ServeDigital.Infrastructure.Persistence.Interceptors;
using ServeDigital.Infrastructure.Services;

namespace ServeDigital.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── EF Core interceptors (must be registered before DbContext) ─────────
        services.AddSingleton<AuditableEntityInterceptor>();

        // ── EF Core / PostgreSQL ───────────────────────────────────────────────
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            var interceptor = sp.GetRequiredService<AuditableEntityInterceptor>();
            options
                .UseNpgsql(
                    configuration.GetConnectionString("DefaultConnection"),
                    npgsql => npgsql.MigrationsAssembly(
                        typeof(ApplicationDbContext).Assembly.FullName))
                .AddInterceptors(interceptor);
        });

        // Register the concrete context as the interface used by Application handlers
        services.AddScoped<IApplicationDbContext>(
            sp => sp.GetRequiredService<ApplicationDbContext>());

        // ── ASP.NET Core Identity ──────────────────────────────────────────────
        // Cookie auth is configured in Program.cs via AddAuthentication / AddCookie.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;

                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        // ── Application services ───────────────────────────────────────────────
        services.AddScoped<IAuditService, AuditService>();
        services.AddSingleton<ICaseReferenceGenerator, CaseReferenceGenerator>();
        services.AddScoped<IBusinessNumberGenerator, BusinessNumberGenerator>();
        services.AddScoped<ServeDigital.Infrastructure.Registry.LegacyRegisterImportService>();

        // ── CQRS handlers ──────────────────────────────────────────────────────
        // Business Records
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.CreateBusinessRecord.CreateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.UpdateBusinessRecord.UpdateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.ActivateBusinessRecord.ActivateBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.DeclareCommencement.DeclareCommencementHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.SetTaxIdentificationNumber.SetTaxIdentificationNumberHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.VerifyBusiness.VerifyBusinessHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.SuspendBusinessRecord.SuspendBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRecord.RevokeBusinessRecordHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.AddBusinessActivity.AddBusinessActivityHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.RemoveBusinessActivity.RemoveBusinessActivityHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessActivities.GetBusinessActivitiesHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.AddBusinessRepresentative.AddBusinessRepresentativeHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Commands.RevokeBusinessRepresentative.RevokeBusinessRepresentativeHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRepresentatives.GetBusinessRepresentativesHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecords.GetBusinessRecordsHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.GetBusinessRecordById.GetBusinessRecordByIdHandler>();
        services.AddScoped<
            ServeDigital.Application.BusinessRecords.Queries.CheckDuplicateBusinessName.CheckDuplicateBusinessNameHandler>();

        // Applicant ownership rules
        services.AddScoped<ServeDigital.Application.Authorization.ApplicantAccess>();

        // Process rules administrators can switch
        services.AddScoped<ServeDigital.Application.Settings.ProcessSettingsService>();

        // Name reservations (Certificates of Admissibility)
        services.AddScoped<ServeDigital.Application.NameReservations.NameAvailability>();
        services.AddScoped<ServeDigital.Application.NameReservations.Commands.RequestNameReservationHandler>();
        services.AddScoped<ServeDigital.Application.NameReservations.Commands.DecideNameReservationHandler>();
        services.AddScoped<ServeDigital.Application.NameReservations.Queries.GetNameReservationsHandler>();
        services.AddScoped<ServeDigital.Application.NameReservations.Queries.SearchPublicNamesHandler>();

        // Activity catalog
        services.AddScoped<ServeDigital.Application.Activities.ActivityCatalog>();
        services.AddScoped<
            ServeDigital.Application.Activities.Queries.GetClassification.GetClassificationHandler>();
        services.AddScoped<
            ServeDigital.Application.Activities.Commands.UpdateActivity.UpdateActivityHandler>();
        services.AddScoped<
            ServeDigital.Application.Activities.Commands.SetActivityStatus.SetActivityStatusHandler>();
        services.AddScoped<
            ServeDigital.Application.Activities.Queries.GetActivities.GetActivitiesHandler>();

        // Case Management
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateCase.CreateCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.UpdateDraft.UpdateDraftHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CaptureApplication.CaptureApplicationHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateAmendmentCase.CreateAmendmentCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateRenewalCase.CreateRenewalCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateActivityAdditionCase.CreateActivityAdditionCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.CreateRegisterChangeCase.CreateRegisterChangeCaseHandler>();
        services.AddScoped<ServeDigital.Application.Cases.ApplicantNotifier>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.SubmitCase.SubmitCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.AssignCase.AssignCaseHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.ReviewCompleteness.ReviewCompletenessHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RequestCorrection.RequestCorrectionHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RecordReview.RecordReviewHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Commands.RecordDecision.RecordDecisionHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Queries.GetCases.GetCasesHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Queries.GetCaseById.GetCaseByIdHandler>();
        services.AddScoped<
            ServeDigital.Application.Cases.Queries.GetDocumentChecklist.GetDocumentChecklistHandler>();

        // Document Storage, Generation, Notifications, Jobs
        services.AddScoped<IDocumentStorageService, LocalFileSystemDocumentStorageService>();
        services.AddScoped<IDocumentGeneratorService, ProvisionalDocumentGeneratorService>();
        services.Configure<ServeDigital.Infrastructure.Certificates.CertificateOptions>(
            configuration.GetSection(ServeDigital.Infrastructure.Certificates.CertificateOptions.SectionName));
        services.AddSingleton<ServeDigital.Infrastructure.Certificates.QuestPdfCertificateRenderer>();
        services.AddSingleton<ICertificateRenderer>(sp => sp.GetRequiredService<ServeDigital.Infrastructure.Certificates.QuestPdfCertificateRenderer>());
        services.AddSingleton<IApplicationFormRenderer>(sp => sp.GetRequiredService<ServeDigital.Infrastructure.Certificates.QuestPdfCertificateRenderer>());
        services.AddScoped<ServeDigital.Application.Certificates.IssueCertificateHandler>();
        services.AddScoped<ServeDigital.Application.Certificates.IssueFeeReceiptHandler>();
        services.AddScoped<ServeDigital.Application.Cases.Queries.GetApplicationForm.GetApplicationFormHandler>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IBackgroundJobService, HangfireBackgroundJobService>();
        services.AddScoped<OverdueApplicationsJob>();

        // Documents
        services.AddScoped<
            ServeDigital.Application.Documents.Commands.UploadDocument.UploadDocumentHandler>();
        services.AddScoped<
            ServeDigital.Application.Documents.Commands.GenerateProvisionalCertificate.GenerateProvisionalCertificateHandler>();
        services.AddScoped<
            ServeDigital.Application.Documents.Queries.GetDocumentById.GetDocumentByIdHandler>();
        services.AddScoped<
            ServeDigital.Application.Documents.Queries.GetDocuments.GetDocumentsHandler>();
        services.AddScoped<
            ServeDigital.Application.Documents.Queries.DownloadDocument.DownloadDocumentHandler>();

        // Reporting
        services.AddScoped<
            ServeDigital.Application.Reporting.Queries.GetDashboardSummary.GetDashboardSummaryHandler>();
        services.AddScoped<
            ServeDigital.Application.Reporting.Queries.GetCaseReport.GetCaseReportHandler>();
        services.AddScoped<
            ServeDigital.Application.Reporting.Queries.ExportCaseReport.ExportCaseReportHandler>();

        // Notifications
        services.AddScoped<
            ServeDigital.Application.Notifications.Queries.GetNotifications.GetNotificationsHandler>();
        services.AddScoped<
            ServeDigital.Application.Notifications.Commands.MarkNotificationRead.MarkNotificationReadHandler>();
        services.AddScoped<
            ServeDigital.Application.Notifications.Commands.MarkAllNotificationsRead.MarkAllNotificationsReadHandler>();

        return services;
    }
}
