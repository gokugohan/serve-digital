using Microsoft.EntityFrameworkCore;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Documents;
using ServeDigital.Domain.Governance;
using ServeDigital.Domain.Notifications;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the EF Core DbContext exposed to the Application layer.
/// Keeps the Application layer independent of Infrastructure implementation details.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<BusinessRecord> BusinessRecords { get; }
    DbSet<BusinessRecordHistory> BusinessRecordHistories { get; }
    DbSet<BusinessActivity> BusinessActivities { get; }
    DbSet<EconomicActivity> EconomicActivities { get; }
    DbSet<ClassificationHeading> ClassificationHeadings { get; }
    DbSet<NameReservation> NameReservations { get; }
    DbSet<BusinessRepresentative> BusinessRepresentatives { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<RegistrationCase> RegistrationCases { get; }
    DbSet<CaseStatusHistory> CaseStatusHistories { get; }
    DbSet<CaseAssignment> CaseAssignments { get; }
    DbSet<CompletenessReview> CompletenessReviews { get; }
    DbSet<CorrectionRequest> CorrectionRequests { get; }
    DbSet<CorrectionItem> CorrectionItems { get; }
    DbSet<ReviewRecord> ReviewRecords { get; }
    DbSet<DecisionRecord> DecisionRecords { get; }
    DbSet<Document> Documents { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<ProcessSettings> ProcessSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
