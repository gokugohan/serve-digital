# SD-DOC-06 — Technical Design

**Product:** SERVE Digital  
**Document ID:** SD-DOC-06  
**Version:** 0.2 — Rebaselined  
**Status:** Proposed technical baseline  
**Architecture style:** Modular monolith  
**Backend:** .NET 10 LTS / ASP.NET Core  
**Frontend:** Next.js, React, TypeScript  
**Database:** PostgreSQL / Entity Framework Core  
**Background processing:** Hangfire  
**Date:** 20 October 2026

---

## 1. Purpose

This document defines the target technical architecture for SERVE Digital, an independently developed business registration and verification information system intended for institutional evaluation and potential adoption by SERVE, I.P.

The architecture is designed for a persistent, deployable, secure, and maintainable application. It is not designed as a static demonstration or throwaway prototype.

The system will initially operate against a new database. Integration with existing government systems, import of existing business records, and official production operation require appropriate authorisation and additional validation.

## 2. Architectural Objectives

The architecture shall:

1. Maintain a single authoritative database for the application’s managed records.
2. Enforce business rules in the backend and domain/application layers.
3. Preserve traceability for material changes and administrative decisions.
4. Enforce authentication, authorisation, and data-access restrictions server-side.
5. Support reliable case processing and concurrent users.
6. Support background jobs without bypassing business rules.
7. Allow individual business modules to evolve without premature microservice decomposition.
8. Support automated testing, repeatable deployment, and controlled database evolution.
9. Separate business data from documents, operational logs, and secrets.
10. Provide a documented path toward authorised integrations and institutional adoption.

## 3. Technology Baseline

| Component | Technology | Purpose |
|---|---|---|
| Backend runtime | .NET 10 LTS | Supported application runtime, subject to lifecycle verification at deployment. |
| API framework | ASP.NET Core Web API | HTTP endpoints, validation, authentication, authorisation, and API documentation. |
| Application language | C# | Domain and application implementation. |
| Frontend | Next.js, React, TypeScript | Responsive staff and, if required, applicant-facing interfaces. |
| Relational database | PostgreSQL | Persistent authoritative application records. |
| ORM | Entity Framework Core | Database access, mappings, transactions, and migrations. |
| Background processing | Hangfire | Scheduled and queued jobs with persistent job storage. |
| Authentication | ASP.NET Core Identity or approved external identity provider | User and authentication lifecycle. |
| API documentation | OpenAPI | Versioned and testable API contracts. |
| Local development | Docker Compose | Reproducible local infrastructure. |
| Backend testing | xUnit and ASP.NET Core integration testing | Domain, application, API, and integration tests. |
| Frontend testing | Vitest and React Testing Library | Component and frontend behaviour tests. |
| End-to-end testing | Playwright | User workflow tests. |
| Source control | Git | Version history and controlled changes. |
| CI/CD | A suitable automated pipeline | Build, test, security checks, and release artefacts. |

Exact package versions shall be pinned and reviewed for compatibility, support status, and security before implementation. Hangfire licensing and deployment requirements must be reviewed against the intended use and selected edition.

## 4. High-Level Architecture

```text
Users
  |
  v
Next.js Web Application
  |
  | HTTPS / versioned API
  v
ASP.NET Core API
  |
  +-- Authentication and Authorisation
  |
  +-- Application Layer
  |     +-- Business Registry
  |     +-- Registration Cases
  |     +-- Workflow and Decisions
  |     +-- Document Management
  |     +-- Reporting
  |     +-- Administration
  |
  +-- Domain Layer
  |     +-- Business Rules
  |     +-- Entities and Value Objects
  |     +-- State Transitions
  |
  +-- Infrastructure Layer
        +-- Entity Framework Core
        +-- PostgreSQL
        +-- Document Storage
        +-- Hangfire
        +-- External Integration Adapters

Operational Services
  +-- Structured Logging
  +-- Health Monitoring
  +-- Backup and Recovery
  +-- Deployment and Configuration
```

The initial deployment may host the API and Hangfire server within the same application process. As operational needs grow, the background worker may be separated into a dedicated deployment without redesigning the business modules.

## 5. Architectural Style and Module Boundaries

SERVE Digital shall use a **modular monolith**.

A modular monolith provides strong internal separation while keeping deployment and operations manageable for a solo developer or small future team.

The application shall not be decomposed into microservices without a demonstrated requirement involving independent scaling, ownership, availability, or deployment.

### 5.1 Proposed modules

**Identity and Access Management**
- User lifecycle.
- Role and permission administration.
- Authentication configuration.
- Security-relevant account events.

**Business Registry**
- Business identity and identifiers.
- Business names and addresses.
- Activities and representatives.
- Business status and historical changes.

**Case Management**
- Application creation and submission.
- Case assignments.
- Correction requests.
- Review records.
- Decision records.
- Case history.

**Workflow**
- State-transition validation.
- Role and permission checks.
- Required action validation.
- Workflow configuration and history.

**Document Management**
- Document metadata.
- File references and versions.
- Controlled document retrieval.
- Approved template generation.
- Document verification support where authorised.

**Reporting**
- Operational summaries.
- Search and filter operations.
- Processing metrics.
- Controlled report exports.

**Audit and Compliance**
- Audit event recording.
- Authorised audit searches.
- Security and administrative event review.
- Retention support.

**Administration**
- Reference data.
- Configuration management.
- Restricted administrative operations.

### 5.2 Dependency rules

- The Domain layer shall not depend on the database, web framework, or external services.
- The Application layer shall coordinate use cases and depend on the Domain layer.
- The Infrastructure layer shall implement persistence and external-service adapters.
- The API layer shall translate HTTP requests and responses into application operations.
- The frontend shall communicate through documented APIs and shall not access the database directly.
- Cross-module changes shall use explicit application interfaces or documented domain contracts.
- Database transactions shall be coordinated at appropriate application use-case boundaries.

## 6. Repository Structure

The initial repository should be:

```text
serve-digital/
├── src/
│   ├── ServeDigital.Api/
│   ├── ServeDigital.Application/
│   ├── ServeDigital.Domain/
│   ├── ServeDigital.Infrastructure/
│   └── ServeDigital.Worker/            # Add when separately deployed
├── frontend/
│   └── serve-digital-web/
├── tests/
│   ├── ServeDigital.UnitTests/
│   ├── ServeDigital.IntegrationTests/
│   ├── ServeDigital.ArchitectureTests/
│   └── frontend/
├── deployment/
│   ├── docker-compose.yml
│   └── environments/
├── docs/
│   ├── requirements/
│   ├── architecture/
│   ├── security/
│   ├── operations/
│   ├── data-governance/
│   └── migration/
├── scripts/
├── .editorconfig
├── .gitignore
├── README.md
└── ServeDigital.sln
```

The Worker project is optional during initial development. It shall be introduced when a separate worker process provides operational value. Background job definitions and their business logic should remain appropriately separated from HTTP controllers.

## 7. Database Design

PostgreSQL shall be the authoritative store for the application's structured business and workflow records.

### 7.1 Initial logical model

```text
Identity
  User
  Role
  Permission
  RolePermission

Registry
  BusinessRecord
  BusinessIdentifier
  BusinessName
  BusinessAddress
  BusinessActivity
  BusinessRepresentative

CaseManagement
  RegistrationCase
  CaseType
  CaseStatusHistory
  CaseAssignment
  CompletenessReview
  CorrectionRequest
  CorrectionItem
  ReviewRecord
  DecisionRecord

Documents
  Document
  DocumentVersion

Governance
  AuditEvent
  ReferenceData
  ReferenceDataVersion

Operations
  Notification
  OutboxMessage                  # If required for reliable event dispatch
```

This is a logical model. The physical schema must be refined through detailed entity definitions, relationship analysis, and migration design.

### 7.2 BusinessRecord

Proposed fields include:

- `Id`: internal primary key.
- `BusinessNumber`: unique business identifier when an approved numbering policy exists.
- `LegalName`: validated business name.
- `BusinessType`: reference to an approved business type.
- `Status`: current controlled status.
- `CreatedAtUtc`: creation timestamp.
- `CreatedByUserId`: creating actor.
- `UpdatedAtUtc`: last update timestamp.
- `UpdatedByUserId`: last updating actor.
- `RowVersion` or equivalent concurrency token.

Additional attributes shall be determined by confirmed requirements. A placeholder numbering format must not be presented as an official identifier.

### 7.3 RegistrationCase

Proposed fields include:

- `Id`.
- `CaseReference`.
- `CaseTypeId`.
- `ApplicantId`.
- `BusinessRecordId`, nullable until the appropriate business record exists.
- `Status`.
- `SubmittedAtUtc`.
- `AssignedToUserId`, where applicable.
- `CreatedAtUtc`.
- `CreatedByUserId`.
- `UpdatedAtUtc`.
- `RowVersion`.

The system shall enforce appropriate uniqueness constraints and validate case-reference generation according to an approved policy.

### 7.4 CaseStatusHistory

Each recorded transition should capture:

- Case identifier.
- Previous status.
- New status.
- Actor.
- Timestamp.
- Reason or comment where required.
- Related action or correlation identifier where appropriate.

The application must not rely solely on the current status column to reconstruct a case's history.

### 7.5 DecisionRecord

A decision record should capture:

- Associated case.
- Decision type.
- Decision outcome.
- Deciding user.
- Decision timestamp.
- Recorded reasons and references as applicable.
- Relevant supporting document references.
- Whether the decision has been superseded or formally corrected, where permitted.

A recorded decision should not be silently overwritten. Corrections or reversals must follow explicit, authorised processes.

### 7.6 AuditEvent

Audit events should include:

- Event identifier.
- Timestamp.
- Actor or system identity.
- Action type.
- Target entity type and identifier.
- Outcome.
- Correlation identifier.
- Relevant changed-field summary or other approved audit detail.

Audit records must avoid unnecessary sensitive data. Passwords, session secrets, access tokens, and other credentials must never be recorded.

### 7.7 Database constraints and concurrency

The database shall enforce, as applicable:

- Primary and foreign keys.
- Unique business identifiers.
- Required-field constraints.
- Appropriate indexes.
- Referential integrity.
- Valid relationships between records.

Optimistic concurrency shall be used where conflicting updates are possible. A stale update must produce a controlled conflict response rather than silently replacing newer information.

### 7.8 Transaction boundaries

Operations that must be atomic shall use a database transaction.

For example, recording an eligible approval and creating the corresponding business record must either complete consistently or roll back. The precise transaction boundary depends on the approved domain model.

Long-running external calls shall not be performed while holding unnecessary database locks. Reliable asynchronous side effects may require an outbox pattern or equivalent mechanism.

## 8. Application and API Design

### 8.1 API conventions

- Use `/api/v1/` for the initial API version.
- Use consistent resource naming.
- Validate requests on the server.
- Return appropriate HTTP status codes.
- Use a consistent error-response structure.
- Document API contracts with OpenAPI.
- Apply pagination, filtering, and sorting limits.
- Avoid exposing database entities directly as public API contracts.
- Include correlation identifiers in operational diagnostics.
- Apply authentication and authorisation to every protected operation.

### 8.2 Proposed endpoints

| Endpoint | Purpose |
|---|---|
| `GET /api/v1/business-records` | Search and list authorised business records. |
| `POST /api/v1/business-records` | Create a business record where permitted. |
| `GET /api/v1/business-records/{id}` | Retrieve a business profile. |
| `PATCH /api/v1/business-records/{id}` | Apply permitted changes. |
| `GET /api/v1/registration-cases` | Search cases within the user's authorised scope. |
| `POST /api/v1/registration-cases` | Create a case. |
| `POST /api/v1/registration-cases/{id}/submit` | Submit a case after validation. |
| `POST /api/v1/registration-cases/{id}/completeness-review` | Record a completeness assessment. |
| `POST /api/v1/registration-cases/{id}/correction-requests` | Request missing or corrected information. |
| `POST /api/v1/registration-cases/{id}/assignments` | Assign or reassign a case. |
| `POST /api/v1/registration-cases/{id}/reviews` | Record a review. |
| `POST /api/v1/registration-cases/{id}/decisions` | Record an authorised decision. |
| `GET /api/v1/registration-cases/{id}/history` | Retrieve authorised case history. |
| `GET /api/v1/dashboard/summary` | Retrieve authorised dashboard metrics. |
| `GET /api/v1/audit-events` | Search audit events with appropriate permissions. |

These are proposed API contracts. Request schemas, response DTOs, validation rules, and authorisation policies must be specified before implementation.

### 8.3 Error handling

The API shall distinguish, where appropriate:

- Invalid request.
- Unauthenticated request.
- Unauthorised operation.
- Resource not found.
- State-transition conflict.
- Concurrency conflict.
- Business-rule violation.
- Rate limit exceeded.
- Unexpected server failure.

Errors shall not reveal stack traces, database details, secrets, or sensitive information to ordinary clients.

## 9. Authentication and Authorisation

### 9.1 Authentication model

For an initial same-origin deployment, a secure server-managed cookie session is a suitable default. ASP.NET Core Identity may be used for local account management.

If an approved institutional identity provider becomes available, integration can be assessed separately.

The authentication design shall include:

- Secure password hashing when local passwords are used.
- Secure, HTTP-only cookies where cookie authentication is used.
- Appropriate `Secure` and `SameSite` settings.
- CSRF protection for cookie-authenticated state-changing requests.
- Session expiration and logout behaviour.
- Login throttling or equivalent abuse controls.
- Account recovery procedures.
- Optional multifactor authentication, with mandatory requirements determined by the security assessment.
- No secrets stored in frontend source code.

### 9.2 Authorisation model

Use role-based access control with policy-based authorisation for sensitive operations.

A role may grant general permissions, while policies enforce additional conditions such as case assignment, decision authority, record scope, or separation of duties.

The frontend may hide unavailable actions for usability, but the backend remains the security boundary.

## 10. Workflow Engine and Business Rules

The initial workflow engine shall be implemented using explicit application services and domain rules rather than a generic workflow platform.

Each transition shall define:

- Current state.
- Target state.
- Permitted initiating roles or policies.
- Required fields and supporting evidence.
- Preconditions.
- Transactional effects.
- Audit requirements.
- Notification or background-job effects, if any.

For example, submission shall validate mandatory information before changing a case from Draft to Submitted.

Decision recording shall verify that the case is eligible for a decision and that the actor has the required authority.

Legal rules shall be configured or implemented only after they have been documented and validated. The system must not invent statutory deadlines, fees, eligibility criteria, or decision powers.

## 11. Background Processing with Hangfire

Hangfire shall support tasks suitable for asynchronous execution, including:

- Scheduled reminders.
- Notification dispatch.
- Report generation.
- Approved data-import jobs.
- Retryable external integration tasks.
- Maintenance and reconciliation jobs.

### 11.1 Job design

- Jobs shall be idempotent where practical.
- Retry policies shall distinguish transient failures from permanent business errors.
- Job execution shall be observable.
- Failed jobs shall be diagnosable and recoverable.
- Job arguments shall avoid unnecessary personal or confidential data.
- Business-rule validation shall remain enforced in application services.
- Job storage and dashboard access shall be secured.
- The Hangfire dashboard shall not be publicly exposed without authentication and strict authorisation.

Hangfire shall not be used as a substitute for transactional consistency. Where database updates and event dispatch must be reliably coordinated, use a documented outbox or equivalent pattern.

## 12. Document Storage and Generation

Binary document content should be stored in controlled file or object storage, with metadata and references stored in PostgreSQL.

Possible deployment choices include:

- A protected filesystem volume for a small, controlled initial deployment.
- S3-compatible object storage for deployments requiring more flexible scaling and storage controls.

The storage choice shall be documented and tested.

Controls shall include:

- File type and size validation.
- Malware scanning where appropriate to the threat model.
- Non-public storage by default.
- Authorised retrieval.
- Document version history.
- Integrity checks where required.
- Backup and recovery.
- Retention and disposal procedures.

Generated documents shall use approved templates and authoritative application data. Any digital signatures, official seals, legal certification, or public verification service require separately validated authority and requirements.

## 13. Audit and Data Governance

Audit logging shall be integrated into material business operations, not added as an afterthought.

The system shall distinguish:

- Business history.
- Case workflow history.
- Security events.
- Administrative configuration changes.
- Technical application logs.

These categories have different access, retention, and operational purposes.

Ordinary application users shall not have unrestricted update or deletion privileges over audit records. More robust tamper-resistance may be implemented through restricted database roles, protected log forwarding, and separately controlled storage.

Audit events must not be treated as a substitute for backups or full record-history design.

Data governance shall define:

- Data classification.
- Data ownership and stewardship.
- Lawful collection and processing.
- Access and disclosure rules.
- Retention and archival.
- Correction and deletion procedures.
- Data export and transfer controls.
- Data provenance for imported information.

The exact policy must be confirmed against applicable law and approved operational requirements.

## 14. Frontend Design

The Next.js application shall provide responsive, role-appropriate workflows.

Initial interface areas:

- Sign-in and account management.
- Dashboard.
- Business registry search and profile.
- Registration case list and detail.
- Application entry and validation.
- Completeness review.
- Correction request and response.
- Assignment and review.
- Decision recording.
- Case and audit history.
- Document management.
- Administration and reference data.

The frontend shall use typed API contracts where practical and maintain a clear separation between presentation, API communication, and business behaviour.

Forms shall provide accessible labels, validation feedback, confirmation for consequential actions, and clear status information.

The frontend must not independently decide whether a user may perform a protected action.

## 15. Testing Strategy

### 15.1 Unit tests

Cover domain rules and application services, including:

- Valid and invalid state transitions.
- Required-field validation.
- Decision eligibility.
- Role-dependent business rules.
- Duplicate-detection logic.
- Reference-data validation.
- Error and boundary cases.

### 15.2 Integration tests

Verify:

- API authentication and authorisation.
- Database persistence.
- Entity Framework Core mappings.
- Transactions and rollback.
- Concurrency conflict handling.
- Audit event creation.
- Hangfire job configuration and persistence.
- Document access controls.
- Migration from a clean database.

Integration tests should use a controlled PostgreSQL environment where database behaviour matters. An in-memory database alone is not sufficient to verify PostgreSQL constraints and transaction behaviour.

### 15.3 End-to-end tests

Automate the principal user journeys:

1. Authenticate as an authorised user.
2. Create a business record.
3. Create and submit a registration case.
4. Record a completeness result.
5. Request and submit corrections.
6. Assign the case.
7. Review the case.
8. Record an eligible decision.
9. Verify the resulting record and history.
10. Confirm that a user without the required permission cannot perform the decision.

Tests shall use clearly identified non-production data.

### 15.4 Security tests

Include:

- Broken access control checks.
- Authentication and session tests.
- Input validation and injection tests.
- CSRF testing where applicable.
- File-upload validation.
- Dependency vulnerability scanning.
- Secret scanning.
- Audit access restrictions.
- Security configuration checks.

## 16. Deployment Architecture

### 16.1 Initial environment

Docker Compose may orchestrate:

- Next.js web application.
- ASP.NET Core API.
- PostgreSQL.
- Optional dedicated worker.
- Optional local document-storage service.

Development containers shall use non-production credentials and data.

### 16.2 Production-oriented environment

A production deployment should include:

- HTTPS termination and controlled ingress.
- Application hosting with appropriate resource limits.
- Private database networking.
- Restricted database credentials.
- Persistent database storage.
- Protected document storage.
- Managed secret configuration.
- Centralised logs and health monitoring.
- Automated, protected backups.
- Tested restoration procedures.
- Controlled deployment and rollback.
- Environment-specific configuration.
- Restricted administrative access.

The precise infrastructure may be a suitably secured VPS or another hosting environment. Hosting must be selected based on security, data location, operational support, availability, cost, and institutional requirements.

### 16.3 Environment separation

Maintain distinct environments:

- Development.
- Automated testing.
- Staging / acceptance.
- Production, only after the necessary approvals.

Production secrets and records shall not be copied into development or testing environments without explicit authorisation and appropriate safeguards.

## 17. Database Migrations and Release Management

Database schema changes shall be managed through version-controlled Entity Framework Core migrations.

Release requirements:

1. Review migration scripts and schema impact.
2. Test migrations against a clean database.
3. Test upgrade from the previous supported schema.
4. Back up the target database before high-risk changes.
5. Define rollback or forward-recovery procedures.
6. Confirm application compatibility with the target schema.
7. Record the deployed application and migration versions.

Production schema changes shall not be performed manually without an approved, documented operational procedure.

## 18. Monitoring, Backup, and Recovery

### 18.1 Monitoring

Monitor:

- Application health.
- API error rates and response times.
- Database connectivity and resource usage.
- Failed background jobs.
- Storage capacity.
- Authentication failures and suspicious activity.
- Backup success and age.
- Relevant security and administrative events.

Logs must be structured, access-controlled, and configured to minimise sensitive information.

### 18.2 Backup and recovery

The operational plan shall define:

- Database backup method and frequency.
- Document-storage backup method.
- Backup encryption and access restrictions.
- Retention and off-site or separate failure-domain storage.
- Recovery procedures.
- Recovery objectives.
- Restoration testing frequency.

Initial planning assumptions may use a recovery point objective (RPO) of 24 hours and a recovery time objective (RTO) of 8 hours. These are provisional targets and must be validated against business impact and available infrastructure.

A backup is not considered proven until restoration has been successfully tested and documented.

## 19. Performance and Scalability

The initial architecture shall prioritise correct data modelling, query efficiency, indexing, observability, and reliable transactions.

Performance work shall be based on measured results.

The system shall support:

- Pagination for potentially large record lists.
- Appropriate database indexes.
- Efficient query projections.
- Controlled report exports.
- Background execution for expensive tasks.
- Connection and resource management.
- Monitoring of slow queries and API endpoints.

Initial performance targets shall be established through load testing. Proposed PRD targets must be validated against representative workloads rather than treated as guarantees.

The modular monolith may be scaled vertically or through multiple application instances, subject to session handling, database capacity, and background-job deployment design.

## 20. Integration Strategy

Future integrations may include identity providers, authorised government registries, payment services, notification gateways, and other relevant systems.

No integration shall be assumed available merely because a public website or API endpoint exists.

Each integration requires:

- Documented business purpose.
- Legal basis and institutional authorisation.
- Approved interface and authentication method.
- Data-sharing and privacy assessment.
- Error handling and retry strategy.
- Logging and monitoring.
- Versioning and change management.
- Reconciliation procedures where necessary.

The application shall use adapters or interfaces to isolate external dependencies from core business logic.

## 21. Data Import and Migration Strategy

The initial database shall be created independently and populated through the application's own authorised workflows.

A future import or migration project must begin only after:

1. The data owner and lawful basis are identified.
2. Access and transfer permissions are documented.
3. Source schema and data quality are assessed.
4. Field mappings and transformation rules are approved.
5. Duplicate resolution rules are defined.
6. Validation and reconciliation criteria are established.
7. A test migration is completed.
8. Cutover, rollback, and audit arrangements are approved.

Imported records must preserve source provenance where required. The system shall not claim that its database is an official or complete registry unless this status has been formally established.

## 22. Security Threat Model

The initial threat model shall consider:

- Unauthorised access to business and personal information.
- Privilege escalation.
- Improper approval of applications.
- Manipulation of business records.
- Forged or altered documents.
- SQL injection and cross-site scripting.
- Cross-site request forgery where applicable.
- Stolen credentials and compromised sessions.
- Malicious or oversized document uploads.
- Abuse of background jobs or administrative dashboards.
- Data leakage through logs, exports, or backups.
- Ransomware, accidental deletion, and infrastructure failure.
- Supply-chain vulnerabilities.
- Unauthorised migration or integration activity.

Controls shall be prioritised by likelihood, impact, and the data and operations exposed. A formal risk assessment must precede real operational deployment.

## 23. Architectural Decisions

**ADR-001 — Modular monolith:** Use a modular monolith initially to minimise operational complexity while preserving clear boundaries.

**ADR-002 — PostgreSQL:** Use a relational database as the authoritative store for structured business and workflow records.

**ADR-003 — ASP.NET Core API:** Keep business logic on the server and expose documented APIs to the frontend.

**ADR-004 — Next.js frontend:** Use a typed React application for responsive staff workflows.

**ADR-005 — Hangfire:** Use persistent background processing for eligible scheduled and queued tasks, with secured administration and explicit retry behaviour.

**ADR-006 — New database:** Begin with independently created schema and authorised data only.

**ADR-007 — Audit by design:** Include audit and historical-traceability requirements in domain operations from the beginning.

**ADR-008 — No premature microservices:** Split deployment units only when a measured operational or organisational need justifies it.

**ADR-009 — Explicit legal boundaries:** Do not encode unverified statutory interpretations or issue documents as legally effective without the appropriate approvals.

**ADR-010 — Incremental releases:** Deliver working, tested capabilities in sequence while maintaining the target enterprise architecture.

## 24. Technical Implementation Order

1. Establish the repository, build pipeline, coding standards, and development environment.
2. Create the .NET solution, Next.js application, PostgreSQL environment, and configuration structure.
3. Implement health checks, structured logging, database connectivity, and migrations.
4. Implement identity, authorisation policies, and audit foundations.
5. Implement business registry entities, persistence, validation, and search.
6. Implement registration cases and explicit state-transition rules.
7. Implement completeness review, correction requests, assignments, and review.
8. Implement authorised decision recording and transactional record updates.
9. Implement case history, dashboard metrics, and initial operational reporting.
10. Implement controlled document storage and generation.
11. Extend the system with amendments, renewals, and other validated service workflows.
12. Complete security hardening, load testing, backup restoration, deployment documentation, and institutional evaluation preparation.

The detailed schedule, estimates, dependencies, and release gates shall be established in SD-DOC-07.

## 25. Production Readiness Gate

Before production use with genuine operational records, the project must demonstrate:

- Confirmed legal and institutional authority.
- Approved business processes and decision permissions.
- Approved data handling and retention rules.
- Security review and resolution of critical findings.
- Verified access controls and audit behaviour.
- Successful database migration and recovery testing.
- Backup and restore evidence.
- Monitoring and incident response procedures.
- Tested deployment and rollback procedures.
- Operational ownership and support arrangements.
- User acceptance and documented approval.
- Approved data-import or integration procedures where applicable.

Passing technical tests alone does not confer authority to operate an official government registry.

## 26. Conclusion

SERVE Digital shall be engineered as a genuine, persistent, maintainable enterprise information system. Its initial independent deployment establishes the technical foundation and demonstrates complete, functioning workflows without relying on unauthorised government data.

The architecture prioritises data integrity, secure access, traceable decisions, tested business logic, operational resilience, and future extensibility. Its ultimate adoption by SERVE remains subject to institutional evaluation and the appropriate approvals.

**End of SD-DOC-06 — Version 0.2**