# SD-EVAL-01 — Product Overview and Capability Catalogue

**Product:** SERVE Digital  
**Document ID:** SD-EVAL-01  
**Version:** 1.0  
**Status:** Evaluation Baseline  
**Audience:** SERVE, I.P. Leadership, Technical Evaluators, System Administrators, Legal Assessors  
**Target Platform:** SERVE Digital — Business Registration and Verification Platform  
**Delivery Baseline:** Milestone M7 / M8 Complete (155 automated tests passing)  
**Date:** 22 October 2026  

---

## 1. Executive Overview

SERVE Digital is an enterprise-grade digital business registration, case management, and institutional verification platform developed specifically for the operational context of SERVE, I.P. (Serviço de Registo e Verificação Empresarial, Instituto Público) in Timor-Leste.

The platform eliminates paper dependencies, unverified manual data manipulation, untracked dossier handovers, and data integrity vulnerabilities by implementing an immutable, auditable, and secure transactional architecture.

### Key Operational Characteristics
- **Modular Monolith Architecture:** Single deployable ASP.NET Core (.NET 10 LTS) backend paired with a Next.js (TypeScript/React) interface.
- **Relational PostgreSQL Foundation:** Strict foreign-key constraints, normalized schemas (`registry`, `cases`, `documents`, `identity`, `governance`, `operations`), and index coverage.
- **Server-Enforced Role-Based Access Control (RBAC):** Cookie-authenticated session management with defensive policies enforced at the controller and handler levels.
- **Complete Immutability & Audit Trail:** Structured `AuditEvent` records for every state mutation, lifecycle change, document upload, and administrative review.
- **Robust Asynchronous Background Processing:** Out-of-process job scheduling powered by Hangfire with PostgreSQL persistence.

---

## 2. Implemented Capability Catalogue

### 2.1 Core Business Registry Management
| Capability | Description | Status | Relevant Endpoints |
|---|---|---|---|
| **Business Record Creation** | Initial registration and draft state allocation. | Implemented & Tested | `POST /api/v1/business-records` |
| **Record Lifecycle Control** | Controlled transition through `Draft` → `Active` → `Suspended` → `Revoked`. | Implemented & Tested | `POST /api/v1/business-records/{id}/activate`<br>`POST /api/v1/business-records/{id}/suspend`<br>`POST /api/v1/business-records/{id}/revoke` |
| **Material Change History** | Automated, immutable field-level audit trail (`BusinessRecordHistory`) tracking changes to legal name, business type, and status. | Implemented & Tested | `GET /api/v1/business-records/{id}` |
| **Duplicate Name Prevention** | Pre-submission query to identify identical or confusingly similar registered legal names. | Implemented & Tested | `GET /api/v1/business-records/check-duplicate` |
| **Business Search & Filtering** | Multi-attribute search across legal name, business number, status, and registration date. | Implemented & Tested | `GET /api/v1/business-records` |
| **Business Activities (CAE)** | Management of primary and secondary economic activity classifications. | Implemented & Tested | `POST /api/v1/business-records/{id}/activities`<br>`DELETE /api/v1/business-records/{id}/activities/{code}`<br>`GET /api/v1/business-records/{id}/activities` |
| **Legal Representatives** | Registration and revocation of corporate directors, managers, and legal representatives. | Implemented & Tested | `POST /api/v1/business-records/{id}/representatives`<br>`DELETE /api/v1/business-records/{id}/representatives/{id}`<br>`GET /api/v1/business-records/{id}/representatives` |

### 2.2 Case Management & Registration Workflow
The registration case lifecycle operates as a strict 9-state finite state machine:
`Draft` → `Submitted` → `UnderReview` → `CorrectionRequired` → `Approved` / `Rejected` / `Withdrawn` / `Archived`

| Capability | Description | Status | Relevant Endpoints |
|---|---|---|---|
| **Case Initiation** | Creation of registration, amendment, and renewal cases. | Implemented & Tested | `POST /api/v1/registration-cases`<br>`POST /api/v1/cases/amendments`<br>`POST /api/v1/cases/renewals` |
| **Applicant Submission** | Atomic state transition from Draft to Submitted with validation. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/submit` |
| **Officer Assignment** | Assignment and re-assignment of cases to registered Registration Officers. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/assign` |
| **Completeness Review** | Formal verification of mandatory documentation and statutory prerequisites. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/completeness-review` |
| **Deficiency Handling** | Issuance of structured correction requests with itemized line items. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/request-correction` |
| **Substantive Review** | Detailed evaluation and compliance finding recording. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/record-review` |
| **Decision Recording** | Executive approval or formal rejection with mandatory justification. | Implemented & Tested | `POST /api/v1/registration-cases/{id}/record-decision` |
| **Case Status History** | Immutable, queryable ledger of every state change and assigned actor. | Implemented & Tested | Included in `GET /api/v1/registration-cases/{id}` |

### 2.3 Document Governance & Generation
| Capability | Description | Status | Relevant Endpoints |
|---|---|---|---|
| **Secure Upload** | Whitelist-validated file ingestion (.pdf, .png, .jpg, .docx, .txt, .csv) with 10 MB ceiling. | Implemented & Tested | `POST /api/v1/documents` |
| **Integrity Verification** | SHA256 checksum calculation and verification per uploaded document version. | Implemented & Tested | Internal storage service |
| **Document Versioning** | Immutable document revision history with separate storage metadata. | Implemented & Tested | `GET /api/v1/documents/{id}` |
| **Controlled Retrieval** | Authenticated, streaming file download with access control check. | Implemented & Tested | `GET /api/v1/documents/{id}/download` |
| **Provisional Certificate** | Automated generation of provisional registration documents with mandatory bilingual institutional disclaimer. | Implemented & Tested | `POST /api/v1/documents/cases/{caseId}/generate-provisional` |

### 2.4 Governance, Operational Reporting & Auditing
| Capability | Description | Status | Relevant Endpoints |
|---|---|---|---|
| **Executive Dashboard** | Aggregated operational metrics: active cases, pending reviews, registered entities. | Implemented & Tested | `GET /api/v1/dashboard/summary` |
| **Operational Case Reporting** | Queryable, filterable case analytics by date range, case type, and status. | Implemented & Tested | `GET /api/v1/reports/cases` |
| **Audited Export** | CSV export of case data with automated governance audit logging. | Implemented & Tested | `GET /api/v1/reports/cases/export` |
| **In-App Notifications** | Real-time event notifications for assignments, decisions, and corrections. | Implemented & Tested | `GET /api/v1/notifications`<br>`POST /api/v1/notifications/{id}/read`<br>`POST /api/v1/notifications/read-all` |
| **Immutable Audit Log** | Comprehensive logging of all system mutations in `governance.AuditEvents`. | Implemented & Tested | Internal `IAuditService` |

---

## 3. Role-Based Access Control (RBAC) Matrix

The system defines 4 standard institutional roles with clear boundaries:

| Permission / Action | Administrator | Supervisor | Registration Officer | Applicant |
|---|:---:|:---:|:---:|:---:|
| **Create & Submit Own Case** | — | — | — | **✓** |
| **View Own Submitted Cases** | — | — | — | **✓** |
| **View All Registry Records** | **✓** | **✓** | **✓** | View Only |
| **Manage Registry Records** | **✓** | — | **✓** | — |
| **Assign / Reassign Cases** | **✓** | **✓** | — | — |
| **Conduct Completeness Review** | **✓** | **✓** | **✓** | — |
| **Issue Correction Requests** | **✓** | **✓** | **✓** | — |
| **Record Substantive Decisions** | **✓** | — | **✓** | — |
| **View Dashboard & Reports** | **✓** | **✓** | — | — |
| **Export Case Reports** | **✓** | **✓** | — | — |
| **Access Hangfire Background Jobs** | **✓** | — | — | — |
| **Perform Database Backups/Restores** | **✓** (SysAdmin) | — | — | — |

---

## 4. Operational Boundaries & Legal Notices

1. **Evaluation Status:** The current implementation is an evaluation baseline. It does not replace the official SERVE institutional registry until legal, administrative, and data migration verifications are complete.
2. **Statutory Rules:** Official fees, statutory review deadlines, and formal commercial registry numbering conventions must be finalized in consultation with SERVE legal counsel prior to production launch.
3. **Data Protection:** All test users and business entities in this evaluation baseline are synthetic. No live commercial or personal data from the existing RegiNet database has been loaded into development environments.
