# SD-DOC-05 — Product Requirements Document (PRD)

**Product:** SERVE Digital  
**Product description:** Business Registration and Verification Management System  
**Document ID:** SD-DOC-05  
**Version:** 0.2 — Rebaselined  
**Status:** Proposed product baseline  
**Owner:** Independent project developer  
**Intended institutional stakeholder:** SERVE, I.P., Timor-Leste  
**Classification:** Project documentation  
**Date:** 20 October 2026

---

## 1. Executive Summary

SERVE Digital is an independently developed, enterprise-grade information system intended to support business registration, verification, record management, application processing, official document management, and operational reporting in Timor-Leste.

The system will be built as a functioning software product with a persistent relational database, implemented business rules, controlled workflows, authenticated users, auditable transactions, automated tests, deployment procedures, and operational documentation.

The project is intended to be presented to SERVE, I.P. for evaluation and potential adoption. It is not currently an officially commissioned SERVE system, and no assumption is made that SERVE has approved its requirements, architecture, legal interpretations, or operational procedures.

The initial deployment will use a newly established database. Data will be created through application workflows, approved reference datasets, or other lawful and authorised sources. Existing RegiNet data will not be accessed, copied, or migrated without the necessary permission and arrangements.

The system will be delivered incrementally. Each release must contain working functionality and persistent data rather than static screens or hard-coded business records.

## 2. Product Vision

To provide a secure, maintainable, auditable, and extensible digital platform capable of supporting the lifecycle of business registration and related administrative services in Timor-Leste.

### 2.1 Product objectives

1. Establish a structured, relational business registry.
2. Digitise application intake, review, correction, decision, and closure workflows.
3. Maintain traceable business records and historical changes.
4. Support renewals, amendments, additional activities, and related administrative cases where applicable.
5. Generate and manage controlled administrative documents.
6. Enforce user authentication, role-based access, and separation of duties.
7. Provide operational dashboards, management reports, and controlled data exports.
8. Support reliable deployment, backup, recovery, monitoring, and maintenance.
9. Establish clear integration boundaries for future authorised government systems.
10. Provide a credible, technically substantiated solution that SERVE can evaluate.

### 2.2 Success principles

- Real data persistence, not static application content.
- Business rules enforced by the backend, not solely by the user interface.
- Traceable actions and decisions.
- Least-privilege access and privacy-conscious data handling.
- Tested and reproducible releases.
- Configurable reference data where justified, with controlled changes.
- Explicit distinction between confirmed legal requirements and assumptions awaiting validation.

## 3. Scope

### 3.1 Target product capabilities

The intended product encompasses the following capability areas:

| Capability | Target outcome |
|---|---|
| Identity and access | Manage user accounts, roles, permissions, and account status. |
| Business registry | Maintain structured business identities and their current administrative status. |
| Application management | Create, submit, track, review, and close administrative cases. |
| Registration | Manage initial registration workflows and resulting records. |
| Verification | Validate completeness, check required information, and record review outcomes. |
| Correction management | Request additional information, track responses, and resume processing. |
| Amendments | Process changes to existing business records with historical traceability. |
| Renewals | Manage renewal cases when applicable to the relevant registration or service. |
| Activities | Record business activities and their changes according to approved rules. |
| Representation | Manage representatives and powers of attorney where applicable. |
| Decisions | Record authorised decisions, reasons, responsible users, and timestamps. |
| Documents | Store document metadata, manage versions, and generate controlled outputs. |
| Audit | Preserve attributable histories of relevant changes and administrative actions. |
| Reporting | Provide operational dashboards, case statistics, and authorised exports. |
| Notifications | Provide controlled in-application notifications and configurable reminders. |
| Reference data | Maintain approved lists, categories, statuses, and applicable rules. |
| Administration | Configure system settings through restricted administrative interfaces. |
| Operations | Support monitoring, backups, restoration, deployment, and incident response. |
| Integration | Expose versioned interfaces for future approved integrations. |

This is the target capability set. Delivery may be staged, but a deferred capability must remain visible in the roadmap and must not be represented as completed.

### 3.2 Initial release scope

The first release should establish an operationally meaningful foundation:

- User authentication and role-based authorisation.
- Business record creation, search, viewing, and controlled editing.
- Registration case creation and persistent storage.
- Application submission and completeness checking.
- Correction requests and resubmission.
- Assignment, review, and controlled decision recording.
- Business-record creation or update following an eligible decision.
- Audit history for material business and workflow changes.
- Initial operational dashboard.
- Database migrations, validation, automated tests, and deployment instructions.
- Backup and restore procedures tested in a non-production environment.

The first release must be a working subset of the intended product, not a throwaway prototype. It must not issue legally valid certificates or imply legal registration unless the relevant authority, legal basis, and operational controls have been established.

### 3.3 Exclusions unless separately authorised

- Direct production integration with RegiNet.
- Importing confidential or non-public government records.
- Official operation on behalf of SERVE.
- Issuing legally effective registration documents without approved authority and procedures.
- Automated legal determinations unsupported by approved rules.
- Payments or integration with financial systems without defined requirements and approvals.
- Production hosting of real personal or business records before security, privacy, legal, and operational readiness reviews.
- Reproducing proprietary RegiNet source code, confidential design materials, or protected interface assets.

## 4. Stakeholders and Users

The following roles are proposed and require validation with SERVE.

### 4.1 External stakeholders

- SERVE institutional leadership.
- Registration and verification officers.
- Legal and compliance personnel.
- Information technology and information security personnel.
- Records management and audit personnel.
- Applicants and authorised business representatives.
- Other government entities involved in authorised information exchange.

### 4.2 Proposed system roles

| Role | Principal permissions |
|---|---|
| Applicant / Representative | Create or submit permitted applications, provide information, and view authorised case status. |
| Intake Officer | Register incoming applications, check required fields, and initiate processing. |
| Registration Officer | Process assigned cases and maintain permitted business information. |
| Reviewer | Examine cases, record findings, and request corrections. |
| Decision Officer | Record decisions within explicitly granted authority. |
| Supervisor | Assign work, oversee queues, and review operational exceptions. |
| Registry Officer | Maintain authorised business records and approved amendments. |
| Records Officer | Manage document metadata, retention operations, and records requests within policy. |
| Auditor / Compliance Officer | Read authorised histories, audit evidence, and compliance reports. |
| System Administrator | Manage technical configuration and accounts without automatically receiving unrestricted business-decision authority. |
| Read-only Analyst | Access approved aggregated reports and authorised read-only information. |

Permissions must be assigned independently of display names or frontend navigation. Privileged technical administration must not automatically confer authority to approve business applications.

## 5. Functional Requirements

Priority definitions:

- **Must:** Required for the relevant release to be accepted.
- **Should:** Important capability planned after the initial operational foundation or when dependencies permit.
- **Could:** Optional enhancement subject to value, cost, and validation.

### 5.1 Identity and access management

**FR-001 — Authentication (Must)**  
The system shall authenticate users through a supported, secure authentication mechanism.

**FR-002 — Authorisation (Must)**  
The backend shall enforce permissions for each protected operation and data scope.

**FR-003 — Account lifecycle (Must)**  
Authorised administrators shall create, disable, and manage user accounts, subject to audit logging.

**FR-004 — Separation of duties (Must)**  
The system shall support role and workflow rules that prevent unauthorised users from approving their own work or performing restricted combinations of actions.

**FR-005 — Session security (Must)**  
The application shall implement secure session handling, expiry, logout, and appropriate protection against cross-site request forgery where cookie-based authentication is used.

**FR-006 — Access history (Should)**  
The system should record security-relevant events such as failed authentication, account changes, and privileged operations, without logging credentials or sensitive authentication secrets.

### 5.2 Business registry

**FR-007 — Create business record (Must)**  
Authorised users shall create a business record with a system-generated unique identifier and validated attributes.

**FR-008 — Search business records (Must)**  
Authorised users shall search and filter records using permitted identifiers, names, statuses, and other approved search fields.

**FR-009 — Business profile (Must)**  
The system shall display an authorised business profile, including relevant status, activities, relationships, and record history.

**FR-010 — Controlled updates (Must)**  
Business record changes shall pass server-side validation and permission checks. Material changes shall record the actor, time, and reason where required.

**FR-011 — Duplicate detection (Must)**  
The system shall apply configurable duplicate-detection rules and alert authorised users to possible duplicates. It shall not silently merge records.

**FR-012 — Historical traceability (Must)**  
Material business record changes shall preserve sufficient history to reconstruct the prior and current states in accordance with approved retention rules.

### 5.3 Application and case management

**FR-013 — Create case (Must)**  
An authorised user shall create a case associated with an applicant and, when applicable, an existing business record.

**FR-014 — Case types (Must)**  
The system shall support configured case types, initially including registration and allowing subsequent additions for amendments, renewals, and related services.

**FR-015 — Submission (Must)**  
The system shall validate required information and prevent submission when mandatory requirements are unmet, unless an explicitly authorised exception process applies.

**FR-016 — Completeness review (Must)**  
An authorised officer shall assess completeness using configured rules and record the result.

**FR-017 — Correction request (Must)**  
An authorised officer shall request additional information, identify outstanding items, and record the request.

**FR-018 — Resubmission (Must)**  
The system shall preserve correction history and support resubmission without erasing previous submissions or review outcomes.

**FR-019 — Assignment (Must)**  
Authorised supervisors shall assign and reassign cases, preserving relevant assignment history.

**FR-020 — Review (Must)**  
Reviewers shall record findings, supporting notes, and a recommendation where appropriate.

**FR-021 — Decision (Must)**  
Only users with the required permission shall record an eligible decision. The system shall validate the case state and record the decision, actor, timestamp, and reason or basis where required.

**FR-022 — State transitions (Must)**  
The backend shall enforce an explicit, validated state-transition model. Invalid transitions shall be rejected and logged where appropriate.

**FR-023 — Case history (Must)**  
Users with appropriate access shall view a chronological history of case events, status changes, assignments, correction requests, reviews, and decisions.

**FR-024 — Closure and reopening (Should)**  
The system should support controlled closure and, where policy permits, reopening with recorded justification.

### 5.4 Amendments, renewals, and related services

**FR-025 — Amendments (Should)**  
The system should support amendment cases linked to an existing business record and preserve the effective history of approved changes.

**FR-026 — Renewals (Should)**  
The system should support renewal workflows where legally and operationally applicable.

**FR-027 — Activity changes (Should)**  
The system should support requests to add, remove, or change business activities under approved rules.

**FR-028 — Representation and powers of attorney (Should)**  
The system should record representatives and relevant authorisation documents where required.

**FR-029 — Additional administrative services (Could)**  
Additional service types should be introduced through documented requirements and validated workflow configurations.

### 5.5 Document management

**FR-030 — Document metadata (Must)**  
The system shall record document type, associated case or business record, upload or generation metadata, and access classification as applicable.

**FR-031 — Document storage (Must)**  
Uploaded documents shall be stored using a controlled storage mechanism, not embedded directly in ordinary business-record fields.

**FR-032 — Document access (Must)**  
Document retrieval shall require server-side authorisation and shall respect the access scope of the associated record.

**FR-033 — Version history (Must)**  
The system shall preserve document versions or replacement history where the document's purpose and retention rules require it.

**FR-034 — Document generation (Should)**  
The system should generate approved document templates from authoritative stored data and record template/version metadata.

**FR-035 — Document verification (Should)**  
Where approved by SERVE, generated documents should include a verifiable reference or QR code that resolves through an authorised verification service.

Document verification must not be interpreted as legal certification until the applicable authority, status semantics, and publication rules have been approved.

### 5.6 Audit, reporting, and notifications

**FR-036 — Audit events (Must)**  
The system shall record relevant security, workflow, and data-change events with actor, timestamp, action, target, and outcome as appropriate.

**FR-037 — Audit integrity (Must)**  
Ordinary users shall not be able to modify or delete audit records through application functions. Administrative maintenance shall be restricted and itself auditable.

**FR-038 — Dashboard (Must)**  
The system shall provide authorised operational summaries, including case counts by status and workload indicators.

**FR-039 — Reporting (Must)**  
Authorised users shall obtain defined operational reports using consistent business rules and appropriate access controls.

**FR-040 — Data export (Should)**  
The system should support controlled export of approved reports, with authorisation, data minimisation, and audit records.

**FR-041 — Notifications (Should)**  
The system should provide in-application notifications and scheduled reminders for configured events.

**FR-042 — Background processing (Should)**  
The system should use managed background jobs for eligible tasks such as reminders, report generation, and retryable processing. Background execution shall not bypass authorisation or business rules.

### 5.7 Administration and integration

**FR-043 — Reference data (Must)**  
Authorised administrators shall manage approved reference values with effective dates or version history where required.

**FR-044 — Configuration governance (Must)**  
Material changes to workflow and reference configuration shall be permission-controlled, validated, and auditable.

**FR-045 — API contracts (Must)**  
The backend shall expose documented, versioned APIs for supported client operations.

**FR-046 — Integration boundaries (Should)**  
The system should provide clearly defined interfaces for future approved integrations without depending on unauthorised access to existing systems.

**FR-047 — Operational health (Must)**  
The system shall provide appropriate health checks and structured operational logging without exposing secrets or sensitive records.

## 6. Data Requirements

### 6.1 Core entities

The initial domain model shall consider at least:

- User and Role.
- Permission and RolePermission.
- Applicant and Representative.
- BusinessRecord.
- BusinessIdentifier.
- BusinessAddress.
- BusinessActivity.
- RegistrationCase.
- CaseType.
- CaseStatusHistory.
- CaseAssignment.
- CompletenessReview.
- CorrectionRequest and CorrectionItem.
- ReviewRecord.
- DecisionRecord.
- Document and DocumentVersion.
- AuditEvent.
- ReferenceData and ReferenceDataVersion.
- Notification.
- BackgroundJobExecution metadata where operationally appropriate.

The final model shall be established in the Technical Design and refined through implementation. Not every concept must become a separate table if a documented domain analysis justifies a different structure.

### 6.2 Data integrity

- Primary keys shall be generated using a consistent strategy.
- Foreign keys and uniqueness constraints shall be enforced by the database where applicable.
- Required fields shall be validated both at application and database boundaries.
- Important state changes shall use transactions.
- Concurrent modifications shall be detected and handled explicitly.
- Historical information shall not be silently overwritten where traceability is required.
- Dates and timestamps shall use a consistent storage convention, with user-facing display in the appropriate local time zone.
- Personally identifiable or confidential information shall be minimised and protected.
- Data retention, archival, correction, and deletion rules shall be confirmed against applicable law and approved policy.

### 6.3 Data provenance

Every imported or externally sourced dataset shall have documented provenance, lawful basis, authorisation, mapping rules, validation results, and reconciliation evidence.

Until an authorised data source is established, the system shall operate against a new database populated through its own workflows and clearly identified development or test data.

Synthetic test data shall not be represented as genuine registered businesses.

## 7. Proposed Business Workflow

The initial registration workflow is:

1. Create an application.
2. Capture applicant and proposed business information.
3. Attach required supporting documents.
4. Validate required fields and basic data rules.
5. Submit the application.
6. Conduct completeness review.
7. Request corrections if necessary.
8. Receive and validate resubmitted information.
9. Assign the case to the appropriate reviewer.
10. Complete substantive review.
11. Record an authorised decision.
12. If approved and legally permitted, create or update the relevant business record.
13. Generate any authorised documents.
14. Close the case and preserve the full history.

The precise sequence, role boundaries, legal checks, deadlines, fees, exceptions, and decision semantics require validation against official procedures and applicable legislation.

## 8. Proposed Case States

The initial state model may include:

- Draft
- Submitted
- Under Completeness Review
- Correction Requested
- Resubmitted
- Ready for Review
- Under Review
- Decision Pending
- Approved
- Rejected
- Closed
- Withdrawn

These are proposed technical states, not assertions that SERVE currently uses these exact terms or procedures. The approved state machine must specify permitted transitions, authorised roles, required evidence, and whether each transition changes the legal or administrative status of a record.

## 9. Non-Functional Requirements

The following targets are proposed engineering objectives and must be validated against hosting capacity, expected workloads, operational risk, and institutional requirements.

### 9.1 Security

**NFR-001:** Enforce server-side authorisation on every protected operation.

**NFR-002:** Use secure password handling or a supported identity provider; never store plaintext passwords.

**NFR-003:** Apply secure transport, cookie, session, CSRF, input-validation, and security-header controls appropriate to the deployment.

**NFR-004:** Store secrets outside source control and rotate them using a documented process.

**NFR-005:** Restrict privileged functions and sensitive document access.

**NFR-006:** Perform dependency and vulnerability scanning and resolve release-blocking findings.

**NFR-007:** Apply data minimisation, controlled logging, and privacy-aware error handling.

### 9.2 Reliability and performance

**NFR-008:** Use database transactions for business operations that must succeed or fail atomically.

**NFR-009:** Use optimistic concurrency or an equivalent mechanism for conflicting updates.

**NFR-010:** Design retryable background work to be idempotent where practical.

**NFR-011:** Establish performance baselines using representative, non-sensitive test datasets.

**NFR-012:** Proposed initial target: common read operations should achieve a p95 response time of two seconds or less under the agreed test load, excluding documented external dependencies and large exports.

**NFR-013:** Proposed initial target: the system should support 99.5% monthly availability when deployed on infrastructure that can reasonably meet the target. This is an engineering objective, not a current service commitment.

### 9.3 Maintainability and quality

**NFR-014:** Use documented module boundaries and dependency rules.

**NFR-015:** Maintain automated unit, integration, security-relevant, and end-to-end tests.

**NFR-016:** Apply database migrations through a version-controlled process.

**NFR-017:** Document API contracts and material configuration.

**NFR-018:** Build reproducible application artefacts and automate the release pipeline where feasible.

### 9.4 Auditability and operations

**NFR-019:** Use structured logs and health checks.

**NFR-020:** Document backup frequency, backup protection, retention, and restoration procedures.

**NFR-021:** Test restoration and record the result before production readiness approval.

**NFR-022:** Establish an incident response and recovery procedure.

**NFR-023:** Define proposed recovery objectives with the intended operator. Initial planning assumptions may be RPO of 24 hours and RTO of 8 hours, subject to infrastructure and business-impact validation.

### 9.5 Accessibility and usability

**NFR-024:** Design responsive interfaces for desktop and mobile use.

**NFR-025:** Target WCAG 2.2 AA accessibility practices for relevant user-facing interfaces.

**NFR-026:** Provide clear validation errors, accessible forms, and consistent navigation.

**NFR-027:** Support English during initial development, while keeping the architecture capable of localisation for Tetum and Portuguese if validated as requirements.

## 10. Acceptance Criteria

A release is acceptable only when its declared scope is implemented and tested.

### Initial operational release

- An authorised user can sign in and access only permitted functions.
- A business record can be created, saved, searched, retrieved, and updated according to permissions.
- A registration case can be created and persists after application restart.
- Required-field validation is enforced by the backend.
- A case can pass through the permitted workflow states.
- Correction requests and responses preserve their history.
- Decisions can be recorded only by appropriately authorised users.
- An eligible decision can create or update a business record within a transaction.
- Material changes produce audit events.
- Concurrent updates are detected rather than silently overwriting each other.
- Automated tests cover the primary successful and rejected workflows.
- Database migrations can be applied to a clean environment.
- Deployment and recovery instructions have been exercised in a non-production environment.
- The release contains no known critical security defect.

### Subsequent capability acceptance

Each later release shall define capability-specific acceptance criteria for amendments, renewals, documents, reports, notifications, integrations, and other features before implementation.

## 11. Reporting Requirements

Initial reports should include:

- Cases by status and type.
- Submitted cases by date range.
- Cases awaiting completeness review.
- Cases awaiting correction responses.
- Cases awaiting substantive review or decision.
- Processing time by workflow stage, where timestamps support reliable calculation.
- Workload by assigned officer, subject to approved access policy.
- Registration outcomes by period.
- Audit and administrative activity reports for authorised personnel.

Reports must use documented definitions. A dashboard count must reconcile with the underlying records and filters from which it is calculated.

## 12. Compliance and Legal Validation

The product must not assume that technical functionality establishes legal authority.

Before real operational use, authorised reviewers must confirm:

- The legal basis for each service and decision type.
- Required information and supporting documents.
- Official identifiers and numbering rules.
- Decision-making authority and separation of duties.
- Legal effect and format of issued documents.
- Retention, archival, correction, and deletion obligations.
- Privacy, access, disclosure, and data-sharing requirements.
- Applicable accessibility and records-management obligations.
- Requirements for electronic signatures, payments, or external integrations where relevant.

The project shall maintain a traceability matrix connecting each confirmed obligation to the relevant requirement, implementation, test, and evidence.

## 13. Dependencies and Constraints

- Official legal texts and authoritative interpretations.
- Validation of institutional processes by knowledgeable stakeholders.
- Lawful access to any genuine reference data.
- Appropriate hosting and operational resources.
- Security review and acceptance criteria.
- Institutional approval before claiming official status or production adoption.
- Availability of users for workflow and usability validation.

Where these dependencies remain unresolved, the project shall document assumptions and proceed only with work that does not require unauthorised information or decisions.

## 14. Risks

| Risk | Mitigation |
|---|---|
| Incomplete knowledge of current procedures | Record assumptions; validate workflows with authorised stakeholders. |
| Incorrect legal interpretation | Use official legal texts and obtain qualified review. |
| Unauthorised use of data | Use a new database and documented data provenance. |
| Scope expansion | Prioritise capabilities and maintain a controlled backlog. |
| Solo-developer capacity constraints | Deliver incremental, tested releases and automate repetitive tasks. |
| Security weaknesses | Apply secure defaults, dependency scanning, threat modelling, and independent review where possible. |
| Migration incompatibility | Defer migration until authorised data access and a verified mapping process exist. |
| Unapproved production use | Require an explicit institutional readiness and acceptance gate. |

## 15. Release Strategy

- **Foundation release:** Secure application foundation, database schema, identity, audit infrastructure, and deployment baseline.
- **Core workflow release:** Business records and end-to-end registration case processing.
- **Records and documents release:** Controlled document storage, generation, and history.
- **Operational management release:** Reporting, notifications, reference-data governance, and administrative controls.
- **Extended services release:** Amendments, renewals, representation, and additional approved service workflows.
- **Readiness release:** Security hardening, performance testing, recovery validation, documentation, and institutional evaluation package.

These releases describe intended capability progression, not an assertion that the system is currently ready for production.

## 16. Definition of Done

A requirement is complete only when:

1. Its business rule and acceptance criteria are documented.
2. The backend implementation enforces the required behaviour.
3. The database changes are version-controlled and tested.
4. Authorisation and data-access restrictions are implemented.
5. Audit requirements are satisfied.
6. Automated tests cover expected and important failure cases.
7. The user interface provides appropriate validation and feedback.
8. API and operational documentation are updated.
9. No unresolved critical security issue affects the change.
10. The change has passed review and can be deployed reproducibly.

## 17. Open Questions

The following remain subject to official validation:

- Exact service catalogue and applicable eligibility criteria.
- Required registration fields and official identifiers.
- Applicable fees and payment procedures.
- Legal meaning and permitted transitions of each status.
- Decision authority and appeal or reconsideration procedures.
- Document formats, signatures, and verification requirements.
- Record retention and disclosure rules.
- Approved languages and accessibility needs.
- Expected user counts, volumes, service-level targets, and hosting environment.
- Future integration and migration requirements.
- Official acceptance and production operation arrangements.

## 18. Approval and Change Control

This document is an independently prepared product requirements baseline. It is not an official SERVE specification or legal determination.

Changes to scope, legal assumptions, data handling, or security requirements shall be documented with their rationale, impact, and acceptance criteria. Institutional requirements must be confirmed by authorised stakeholders before production adoption.

**End of SD-DOC-05 — Version 0.2**