# SD-EVAL-04 — Institutional Evaluation and Verification Guide

**Product:** SERVE Digital  
**Document ID:** SD-EVAL-04  
**Version:** 1.0  
**Status:** Evaluation Baseline  
**Audience:** SERVE Evaluation Committee, Legal Assessors, Department Directors, Operations Staff  
**Target Platform:** SERVE Digital — Business Registration and Verification Platform  
**Delivery Baseline:** Milestone M7 / M8 Complete  
**Date:** 22 October 2026  

---

## 1. Purpose of this Guide

This document provides a structured evaluation walkthrough for institutional stakeholders from SERVE, I.P., Timor-Leste. It allows assessors to independently verify the end-to-end functionality, security controls, audit trails, and legal protections built into SERVE Digital.

---

## 2. Pre-Seeded Test Credentials

The local evaluation environment includes 4 test users representing each operational role:

| Role | Email Address | Password | Permissions & Functions |
|---|---|---|---|
| **Applicant** | `applicant@test.serve.tl` | `Applicant1234` | Create, edit, and submit registration, amendment, and renewal cases. |
| **Registration Officer** | `officer@test.serve.tl` | `Officer1234` | Perform completeness reviews, request corrections, record reviews, record decisions. |
| **Supervisor** | `supervisor@test.serve.tl` | `Supervisor1234` | Assign/reassign cases, view operational dashboard, generate case reports and exports. |
| **Administrator** | `admin@test.serve.tl` | `Admin1234` | System configuration, Hangfire job dashboard, complete operational and audit access. |

---

## 3. Step-by-Step Evaluation Scenarios

### Scenario 1: Applicant Case Submission & Duplicate Check
1. **Login:** Authenticate as Applicant (`applicant@test.serve.tl`).
2. **Duplicate Check:** Query `GET /api/v1/business-records/check-duplicate?legalName=Timor%20Trading%20Lda` to confirm no conflicting entity exists.
3. **Case Initiation:** Submit `POST /api/v1/registration-cases` with payload:
   ```json
   {
     "legalName": "Timor Trading Lda",
     "businessType": "LimitedLiabilityCompany"
   }
   ```
4. **Document Attachment:** Upload company bylaws or identity documents via `POST /api/v1/documents`.
5. **Submission:** Transition case to official intake by calling `POST /api/v1/registration-cases/{caseId}/submit`.
6. **Expected Result:** Case status transitions from `Draft` to `Submitted`. Audit event is logged with actor ID and timestamp.

### Scenario 2: Supervisor Assignment & Officer Completeness Review
1. **Login:** Authenticate as Supervisor (`supervisor@test.serve.tl`).
2. **Assign Case:** Call `POST /api/v1/registration-cases/{caseId}/assign` passing the Officer's user ID.
3. **Switch Actor:** Re-authenticate as Registration Officer (`officer@test.serve.tl`).
4. **Completeness Verification:** Call `POST /api/v1/registration-cases/{caseId}/completeness-review` with `{ "isComplete": false, "notes": "Missing certified identity card" }`.
5. **Issue Correction:** Call `POST /api/v1/registration-cases/{caseId}/request-correction` specifying itemized deficiency items.
6. **Expected Result:** Case transitions to `CorrectionRequired`. Notification is dispatched to the Applicant.

### Scenario 3: Decision Recording & Official Registry Generation
1. **Applicant Resubmission:** Applicant uploads requested document and resubmits case.
2. **Officer Review:** Registration Officer records positive completeness and calls `POST /api/v1/registration-cases/{caseId}/record-review`.
3. **Executive Decision:** Officer calls `POST /api/v1/registration-cases/{caseId}/record-decision`:
   ```json
   {
     "decision": "Approved",
     "justification": "Satisfies all legal requirements under Decree-Law on Commercial Registration."
   }
   ```
4. **Expected Result:** 
   - Case transitions to `Approved`.
   - New active `BusinessRecord` is generated in `registry.BusinessRecords` with unique Business Number.
   - Provisional certificate can be generated via `POST /api/v1/documents/cases/{caseId}/generate-provisional`.

---

## 4. Unvalidated Assumptions Requiring Official SERVE Input

The evaluation baseline was developed under technical and operational assumptions that require formal institutional confirmation:

1. **Official Business Numbering (TIN / NIF / SERVE Number):**
   - *Current Implementation:* Uses a format `SRV-YYYY-XXXXX`.
   - *Action Required:* SERVE must provide the statutory numbering algorithm and format conventions used in official Gazettes.
2. **Fee Structures and Payment Integration:**
   - *Current Implementation:* Fees are marked zero or handled out-of-band.
   - *Action Required:* Define statutory fee schedules per business type and identify BCTL / commercial banking gateway requirements.
3. **Statutory Deadlines & SLA Timeframes:**
   - *Current Implementation:* Informational alerts.
   - *Action Required:* Define legal deadlines for completeness reviews, applicant correction responses, and automatic abandonment.
4. **Inter-Agency Data Exchange:**
   - *Current Implementation:* Standalone platform.
   - *Action Required:* Identify future integration protocols for Autoridade Tributária (Tax), Imprensa Nacional, and Social Security.

---

## 5. Recommended Next Steps for Institutional Pilot

1. **Technical Demonstration:** Conduct an end-to-end live walkthrough with SERVE directorate and operational officers.
2. **Legal Alignment Review:** Review data capture fields and bilingual certificates against existing commercial codes.
3. **Sandbox Pilot Deployment:** Deploy an isolated instance in a staging environment for user acceptance testing (UAT) with real case officers.
4. **Data Migration Strategy:** Formalize migration specifications for historical records currently in legacy systems (e.g. RegiNet).
