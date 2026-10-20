# SD-DOC-07 — Implementation Roadmap and Delivery Plan

**Product:** SERVE Digital  
**Document ID:** SD-DOC-07  
**Version:** 0.1  
**Status:** Proposed delivery baseline  
**Product type:** Enterprise Business Registration and Verification Management System  
**Delivery model:** Incremental development by a solo developer  
**Backend:** .NET 10 LTS / ASP.NET Core  
**Frontend:** Next.js, React, TypeScript  
**Database:** PostgreSQL  
**ORM:** Entity Framework Core  
**Background processing:** Hangfire  
**Date:** 20 October 2026

---

## 1. Executive Summary

This roadmap defines the implementation strategy for SERVE Digital, an independently developed enterprise information system intended for evaluation and potential adoption by SERVE, I.P., Timor-Leste.

The project shall be developed as a functional, database-backed application with persistent business records, validated workflows, secure access controls, audit history, document management, operational reporting, and deployment and recovery procedures.

The development strategy is incremental. Each milestone delivers a working and testable portion of the system while preserving the overall target architecture.

The project shall not be treated as a static demonstration or disposable prototype. Development and test environments may use synthetic data, but application behaviour, persistence, validation, authorisation, and workflow execution must be real.

The initial roadmap focuses on establishing a reliable foundation and completing the core registration workflow before extending the system to amendments, renewals, additional services, and integrations.

## 2. Delivery Objectives

The delivery programme shall:

1. Establish a reproducible development and deployment environment.
2. Implement the core domain model and database schema.
3. Establish secure authentication and server-side authorisation.
4. Implement a persistent business registry.
5. Implement the end-to-end registration case lifecycle.
6. Provide controlled review, correction, assignment, and decision workflows.
7. Record material changes and administrative decisions.
8. Introduce document management and reporting.
9. Extend the system with additional validated business services.
10. Establish automated testing, security checks, backup, and recovery procedures.
11. Produce an evaluation package suitable for presentation to SERVE.
12. Maintain a clear boundary between independent development and official institutional adoption.

## 3. Delivery Principles

### 3.1 Build working capabilities, not disconnected screens

A feature is not complete merely because a page exists. It must connect to implemented backend operations, persist data, enforce permissions, handle errors, and pass its acceptance tests.

### 3.2 Establish the data model early

The database shall be designed around business entities, relationships, constraints, and lifecycle history. Database migrations shall be version-controlled from the beginning.

### 3.3 Prioritise end-to-end workflows

The first substantial business milestone shall allow an authorised user to create a record, process a case through permitted states, record a decision, and inspect its history.

### 3.4 Use a modular monolith

Keep business modules separated within one application deployment initially. Introduce a separate worker process only when operational requirements justify it.

### 3.5 Automate repetitive work

Use automated builds, tests, migrations checks, dependency scanning, and repeatable deployment scripts where practical.

### 3.6 Validate legal assumptions

Do not encode unverified statutory rules, official identifiers, fees, legal deadlines, or decision powers as established facts.

### 3.7 Maintain an honest completion status

Distinguish between implemented, tested, reviewed, accepted, and production-ready capabilities.

## 4. Planning Assumptions

The initial estimate assumes:

- One developer performs analysis, implementation, testing, deployment engineering, and documentation.
- Development is undertaken part-time or alongside other responsibilities.
- The developer is reasonably familiar with C#, ASP.NET Core, TypeScript, and relational databases, but may need time to learn individual tools.
- Initial data is created through the new application or obtained from lawful, authorised sources.
- No existing RegiNet integration is available.
- No official legal or operational sign-off is assumed.
- The initial environment can run Docker-based development services.
- Production hosting, institutional support, and external integrations have not yet been approved.

If these assumptions change, the estimates and release sequence must be revised.

## 5. Delivery Strategy

The roadmap is divided into ten phases.

| Phase | Focus | Estimated effort |
|---|---|---:|
| 0 | Project governance and requirements baseline | 1–2 weeks |
| 1 | Development environment and deployment foundation | 1–2 weeks |
| 2 | Domain model and persistent database | 2–3 weeks |
| 3 | Identity, permissions, and audit foundations | 2–3 weeks |
| 4 | Business registry | 2–4 weeks |
| 5 | Core registration workflow | 4–6 weeks |
| 6 | Documents, reporting, and notifications | 3–5 weeks |
| 7 | Amendments, renewals, and extended services | 3–6 weeks |
| 8 | Security, resilience, and operational hardening | 3–5 weeks |
| 9 | Acceptance preparation and institutional evaluation | 2–4 weeks |

**Indicative total:** 23–40 weeks of elapsed development under the stated assumptions, allowing for sequential phases and some work to overlap.

This is a planning range, not a delivery commitment. Learning requirements, legal uncertainty, feature changes, defects, and available weekly hours can extend the schedule.

At approximately 15 focused hours per week, 23–40 weeks represents 345–600 development hours. If substantially fewer hours are available, the project should retain the same engineering principles while extending the calendar.

The estimates include implementation and testing effort at phase level, but not an assumed approval period from SERVE or external authorities.

## 6. Phase 0 — Project Governance and Requirements Baseline

**Estimated duration:** 1–2 weeks

### Objectives

Establish a stable product baseline before significant coding begins.

### Tasks

1. Rebaseline Documents 01–07 and maintain consistent naming and version control.
2. Create a requirements traceability matrix.
3. Identify which requirements are confirmed, assumed, or awaiting validation.
4. Define the first release scope and acceptance criteria.
5. Create an initial risk register.
6. Establish coding standards, branching strategy, and pull-request or self-review checklist.
7. Define data classification and development-data rules.
8. Define the initial security threat model.
9. Identify legal questions requiring qualified review.
10. Create an implementation backlog with priorities and dependencies.

### Deliverables

- Approved internal project baseline.
- Requirements traceability matrix.
- Initial risk register.
- Prioritised backlog.
- Architecture decision register.
- Initial security and data-handling plan.

### Exit criteria

- Each Must requirement has an identifiable implementation and test destination.
- Open legal questions are recorded rather than silently assumed.
- The first implementation milestone is clearly bounded.
- Repository and environment requirements are documented.

## 7. Phase 1 — Development Environment and Deployment Foundation

**Estimated duration:** 1–2 weeks

### Objectives

Create a reproducible environment in which the application can be built, started, tested, and diagnosed.

### Tasks

1. Install and verify the .NET SDK.
2. Install Node.js and the required package manager.
3. Install Docker Engine or Docker Desktop as appropriate to the development environment.
4. Verify PostgreSQL startup and connectivity.
5. Create the repository structure.
6. Create the .NET solution and initial projects.
7. Create the Next.js application using TypeScript.
8. Add Docker Compose for development dependencies.
9. Establish configuration conventions and environment variables.
10. Add API health endpoints.
11. Add structured logging.
12. Configure a basic automated build and test pipeline.
13. Document environment setup and common troubleshooting steps.

### Deliverables

- Working repository.
- Buildable ASP.NET Core API.
- Buildable Next.js frontend.
- Running PostgreSQL environment.
- Reproducible local startup procedure.
- Basic health checks and structured logs.
- Initial automated build pipeline.

### Exit criteria

- A clean checkout can be built using documented instructions.
- The frontend and backend can start.
- The API can connect to PostgreSQL.
- Configuration and secrets are not hard-coded into source control.
- A failed build or test is visible and diagnosable.

## 8. Phase 2 — Domain Model and Persistent Database

**Estimated duration:** 2–3 weeks

### Objectives

Establish the core domain entities and persistence model.

### Tasks

1. Define BusinessRecord and related identity attributes.
2. Define RegistrationCase and case-type structures.
3. Define controlled case states and transition rules.
4. Define Applicant and Representative models.
5. Define assignment, review, correction, and decision entities.
6. Define audit-event and history structures.
7. Configure Entity Framework Core.
8. Create the initial database migrations.
9. Implement database constraints and indexes.
10. Implement repositories or persistence abstractions where justified.
11. Add concurrency handling.
12. Add database integration tests.
13. Test clean database creation and schema upgrade.
14. Document entity relationships and important invariants.

### Deliverables

- Documented domain model.
- Initial PostgreSQL schema.
- Version-controlled migrations.
- Persistence layer.
- Initial domain and integration tests.
- Database setup and upgrade instructions.

### Exit criteria

- A clean database can be created from migrations.
- Core entities can be persisted and retrieved.
- Database constraints reject invalid relationships and duplicate unique identifiers.
- Concurrency behaviour is tested.
- No critical business rule depends exclusively on frontend validation.

## 9. Phase 3 — Identity, Permissions, and Audit Foundations

**Estimated duration:** 2–3 weeks

### Objectives

Establish the security controls required by all subsequent modules.

### Tasks

1. Implement user authentication.
2. Implement secure session management.
3. Define roles and permissions.
4. Implement policy-based authorisation.
5. Add account activation and deactivation.
6. Protect administrative endpoints.
7. Implement separation-of-duties checks for sensitive operations.
8. Create an audit-event recording mechanism.
9. Add audit records for account and permission changes.
10. Add tests for unauthorised and forbidden operations.
11. Review cookie, CSRF, secret-management, and authentication configuration.
12. Document account administration and recovery procedures.

### Deliverables

- Functional authentication.
- Role and permission model.
- Protected API endpoints.
- Audit infrastructure.
- Security integration tests.
- Initial security configuration documentation.

### Exit criteria

- Anonymous users cannot access protected functions.
- Authenticated users cannot perform operations outside their permissions.
- Privileged actions are auditable.
- A technical administrator does not automatically acquire business-decision authority.
- Authentication and authorisation tests pass.

## 10. Phase 4 — Business Registry

**Estimated duration:** 2–4 weeks

### Objectives

Deliver the first complete information-management module.

### Tasks

1. Implement business record creation.
2. Implement record identifiers according to an explicitly provisional or approved policy.
3. Implement business name, type, address, and approved attributes.
4. Implement search, filtering, sorting, and pagination.
5. Implement authorised record detail views.
6. Implement controlled editing.
7. Implement duplicate-detection warnings.
8. Implement record history for material changes.
9. Add frontend forms and validation feedback.
10. Add unit, integration, and end-to-end tests.
11. Verify that search and detail views enforce record-access policies.

### Deliverables

- Persistent business registry.
- Search and filtering interfaces.
- Record detail and edit workflows.
- Duplicate-detection controls.
- Record history.
- Automated tests.

### Exit criteria

An authorised user can create, retrieve, search, and update a business record. Changes persist across restarts, invalid operations are rejected, and material changes can be traced.

The system shall not claim that these records constitute the official national business registry.

## 11. Phase 5 — Core Registration Workflow

**Estimated duration:** 4–6 weeks

### Objectives

Deliver the first complete end-to-end administrative process.

### Tasks

1. Implement case creation and case references.
2. Implement draft and submission workflows.
3. Implement required-field validation.
4. Implement completeness review.
5. Implement correction requests and correction items.
6. Implement resubmission and review history.
7. Implement assignment and reassignment.
8. Implement substantive review records.
9. Implement decision eligibility and authorisation checks.
10. Implement approved and rejected outcomes.
11. Implement transactional creation or update of a business record following an eligible decision.
12. Implement case history.
13. Implement a case-management dashboard.
14. Add automated tests for successful, rejected, and exceptional paths.
15. Conduct an end-to-end workflow test using non-production data.

### Deliverables

- Functional registration-case management.
- Explicit state-transition rules.
- Completeness and correction workflows.
- Assignment and review workflows.
- Authorised decision recording.
- Persistent case history.
- Initial operational dashboard.

### Exit criteria

A test case can travel from creation through submission, review, correction where required, decision, and closure or the approved terminal state.

The workflow must enforce permissions, preserve history, handle invalid transitions, and maintain transactional consistency.

Decision rules remain provisional until validated against authoritative requirements.

## 12. Phase 6 — Documents, Reporting, and Notifications

**Estimated duration:** 3–5 weeks

### Objectives

Provide controlled supporting-document management and operational visibility.

### Tasks

1. Implement document metadata and relationships.
2. Implement protected document storage.
3. Implement upload validation and authorised retrieval.
4. Implement document version history.
5. Add approved document templates.
6. Implement generation metadata and traceability.
7. Implement dashboard metrics.
8. Implement defined operational reports.
9. Add controlled report exports where required.
10. Introduce Hangfire for selected background tasks.
11. Implement in-application notifications and reminders.
12. Add job monitoring, retry rules, and failure handling.
13. Add tests for document access, reporting, and job execution.

### Deliverables

- Controlled document management.
- Initial document-generation capability.
- Operational reporting.
- Background processing.
- Notifications.
- Tests and operational instructions.

### Exit criteria

Documents are stored and retrieved securely, reports reconcile with underlying records, and scheduled jobs can be observed and recovered from failure.

Any generated document with legal significance must remain clearly identified as non-official until the required approval and legal controls are established.

## 13. Phase 7 — Amendments, Renewals, and Extended Services

**Estimated duration:** 3–6 weeks

### Objectives

Extend the core workflow to additional business services validated in the requirements baseline.

### Tasks

1. Define amendment case types and their permitted changes.
2. Implement controlled amendments to existing records.
3. Preserve prior values and effective history.
4. Implement renewal workflows where applicable.
5. Implement activity-change workflows.
6. Implement representative and power-of-attorney management where required.
7. Introduce additional service types through documented application interfaces.
8. Add service-specific validation and acceptance tests.
9. Validate interactions between concurrent cases affecting the same business record.
10. Review whether reference data requires effective dates or versioning.

### Deliverables

- Additional administrative case types.
- Amendment and renewal workflows.
- Extended business-record management.
- Service-specific validation.
- Updated documentation and tests.

### Exit criteria

Each delivered service has explicit eligibility rules, state transitions, permissions, data-integrity controls, and tests.

A feature shall remain deferred if its legal or operational rules cannot be validated sufficiently for safe implementation.

## 14. Phase 8 — Security, Resilience, and Operational Hardening

**Estimated duration:** 3–5 weeks

### Objectives

Establish evidence of technical readiness for controlled evaluation and a future deployment decision.

### Tasks

1. Conduct a threat-model review.
2. Perform dependency and secret scanning.
3. Test access-control boundaries.
4. Review session security and sensitive operations.
5. Review file-upload and document-retrieval controls.
6. Conduct database and API performance testing.
7. Review indexes and slow queries.
8. Configure protected backups.
9. Test database restoration.
10. Test document-storage recovery.
11. Document incident response and recovery procedures.
12. Establish health monitoring and alerting.
13. Test deployment and rollback procedures.
14. Verify database migration procedures.
15. Conduct an accessibility review.
16. Resolve critical security and data-integrity findings.
17. Produce a technical readiness report.

### Deliverables

- Security assessment.
- Performance test report.
- Backup and recovery evidence.
- Monitoring configuration.
- Deployment and rollback procedures.
- Updated operational documentation.
- Outstanding-risk register.

### Exit criteria

Critical security findings are resolved, restoration is demonstrated, release procedures are repeatable, and remaining risks are documented with owners or mitigation plans.

This phase does not itself authorise production operation.

## 15. Phase 9 — Acceptance Preparation and Institutional Evaluation

**Estimated duration:** 2–4 weeks, excluding external review time

### Objectives

Prepare a professional evaluation package for SERVE.

### Tasks

1. Prepare a product overview and capability catalogue.
2. Prepare architecture and deployment diagrams.
3. Prepare the requirements traceability matrix.
4. Prepare a list of validated and unvalidated assumptions.
5. Prepare a data governance and security summary.
6. Prepare test evidence and known limitations.
7. Prepare an operational readiness report.
8. Prepare a controlled evaluation environment with non-sensitive data.
9. Demonstrate end-to-end workflows.
10. Document feedback and requested changes.
11. Establish a formal process for deciding whether to proceed toward adoption.
12. Identify any necessary independent security review, legal review, or migration assessment.

### Deliverables

- Evaluation-ready release.
- Demonstration and test environment.
- Technical documentation package.
- Requirements and test traceability.
- Risk and limitation register.
- Evaluation report template.
- Proposed next-step plan for institutional engagement.

### Exit criteria

The solution can be evaluated against documented capabilities, test evidence, operational procedures, and outstanding risks.

SERVE's acceptance, production use, or replacement of an existing system requires a separate institutional decision.

## 16. First Implementation Milestone

The first coding milestone shall be deliberately small but real.

### Milestone M1 — Reproducible Application Foundation

**Target duration:** 1–2 weeks after the project baseline is ready.

### Required outcomes

- Repository created.
- .NET solution created.
- Next.js application created.
- PostgreSQL available through the documented development environment.
- API and frontend build successfully.
- API connects to PostgreSQL.
- Initial migration can create the database.
- Health endpoints report the application and database status.
- Structured logs are available.
- A basic automated build and test pipeline runs.
- Setup instructions work from a clean checkout.

### Acceptance test

1. Clone the repository into a clean working directory.
2. Follow the documented prerequisites and setup procedure.
3. Start the required services.
4. Apply database migrations.
5. Start the API and frontend.
6. Verify application and database health.
7. Execute the automated tests.
8. Stop and restart the environment.
9. Verify that database state persists.

**Milestone M1 is complete only when the environment works reproducibly.** It is not complete merely because project files or Docker configuration exist.

## 17. Backlog Prioritisation

### Must — Foundation and core workflow

- Buildable development environment.
- Database migrations.
- Authentication and authorisation.
- Business registry.
- Registration cases.
- Completeness and correction workflows.
- Assignment and review.
- Decision recording.
- Audit history.
- Automated tests.
- Deployment and recovery foundations.

### Should — Operational capability

- Document versioning and controlled generation.
- Reporting and exports.
- Notifications and reminders.
- Amendment and renewal workflows.
- Reference-data governance.
- Enhanced monitoring and performance testing.
- Additional security controls based on the threat assessment.

### Could — Later enhancements

- Additional government integrations.
- Advanced analytics.
- Configurable workflow administration beyond the initial requirements.
- Expanded applicant self-service.
- More sophisticated electronic verification.
- Additional languages and accessibility enhancements beyond the validated baseline.

Priorities may be revised only through documented scope decisions and updated acceptance criteria.

## 18. Definition of Done

Every backlog item must satisfy the following applicable criteria:

1. Requirements and acceptance criteria are documented.
2. Implementation follows the agreed architecture.
3. Backend business rules are enforced.
4. Database changes are version-controlled.
5. Authorisation checks are present and tested.
6. Required audit history is implemented.
7. Relevant automated tests pass.
8. Failure and boundary conditions are handled.
9. User-facing validation and error feedback are implemented.
10. API and operational documentation are updated.
11. No known critical security issue remains unresolved for the change.
12. The change can be built and deployed through the documented process.

## 19. Release Management

Use version-controlled releases with a consistent naming convention.

A recommended convention is semantic versioning:

- `0.x.y`: independent development releases before an agreed stable baseline.
- `1.0.0`: the first declared stable release under the project's own acceptance criteria.
- Subsequent minor and patch versions: controlled feature additions and fixes.

A `1.0.0` release does not mean that SERVE has officially adopted the product. Product maturity and institutional authorisation are separate matters.

Every release shall include:

- Version identifier.
- Change summary.
- Database migration notes.
- Test results.
- Known issues.
- Deployment instructions.
- Rollback or recovery guidance appropriate to the release.

## 20. Risk Management

| Risk | Impact | Mitigation |
|---|---|---|
| Solo-developer capacity | Delays and incomplete coverage | Keep milestones bounded, prioritise Must requirements, and automate tests. |
| Unverified business rules | Incorrect workflow behaviour | Maintain an assumptions register and obtain qualified validation. |
| Scope expansion | Schedule instability | Use a prioritised backlog and controlled change decisions. |
| Data-access limitations | Inability to migrate existing records | Build a new database and defer migration until authorised. |
| Security defects | Exposure of sensitive information | Threat modelling, automated scanning, testing, and independent review where possible. |
| Poor data quality | Duplicates and inconsistent records | Define validation, provenance, and reconciliation controls. |
| Deployment failure | Service interruption or data loss | Test migrations, backups, restoration, and rollback procedures. |
| Unapproved institutional use | Legal and operational risk | Separate independent development from official approval and production readiness. |
| Unsupported dependencies | Maintenance and security issues | Pin versions and periodically review lifecycle and advisories. |
| Excessive architectural complexity | Slower delivery and higher maintenance | Use a modular monolith and add infrastructure only when justified. |

## 21. Change Control

Changes affecting the following areas require an explicit review:

- Legal or institutional assumptions.
- Core business workflows.
- Data model and migration strategy.
- Authentication and authorisation.
- Audit and retention requirements.
- Security architecture.
- Integration contracts.
- Production deployment.
- Release scope and acceptance criteria.

Each material change shall record its reason, expected impact, relevant requirements, tests, and approval status.

## 22. Progress Reporting

The developer should maintain a simple weekly record containing:

- Completed backlog items.
- Demonstrably working capabilities.
- Automated test results.
- Known defects.
- Blocked tasks and their causes.
- Decisions made.
- Changes to estimates.
- Risks requiring attention.
- Planned work for the next period.

Progress must be reported against tested outcomes rather than the number of files created or lines of code written.

## 23. Institutional Adoption Gate

Before the solution is treated as an official operational system, the following must be addressed:

- Institutional approval and operational ownership.
- Legal and procedural validation.
- Data ownership and processing authority.
- Security and privacy review.
- Production hosting and support arrangements.
- Approved data import or migration.
- User acceptance and training.
- Backup, recovery, monitoring, and incident response.
- Release and change-management responsibilities.
- Formal acceptance and authority to operate.

The independent project developer may prepare the technical evidence, but cannot substitute for decisions reserved to SERVE or other competent authorities.

## 24. Immediate Next Actions

The next development actions are:

1. Establish the repository and confirm the actual development environment.
2. Verify all required SDKs and tools.
3. Create the solution and initial projects.
4. Configure PostgreSQL and Docker Compose.
5. Implement the first database migration.
6. Add health checks and structured logging.
7. Configure automated builds and initial tests.
8. Complete Milestone M1 before starting the business registry.

No business feature should be considered complete until it has been implemented, persisted, tested, and verified in the running application.

## 25. Conclusion

This roadmap establishes a realistic route to a complete enterprise information system while accounting for independent development, limited resources, and unresolved institutional requirements.

The delivery approach prioritises persistent data, real business workflows, security, traceability, and operational reliability. It allows SERVE Digital to grow incrementally without becoming a static demonstration or accumulating unnecessary architectural complexity.

The next step is to execute Milestone M1 against the actual development environment, record the results, and proceed to the database and identity foundations only after the environment is reproducible.

**End of SD-DOC-07 — Version 0.1**