# SERVE DIGITAL
## 02 — Business Process Assessment and Modelling

**Project:** SERVE Digital — Business Registration and Verification Platform  
**Institution:** Serviço de Registo e Verificação Empresarial, Instituto Público (SERVE, I.P.)  
**Document ID:** SD-DOC-02  
**Version:** 0.1 — Initial Draft  
**Status:** Proposed Business Process Model — Pending Institutional Validation  
**Date:** 20 October 2026  
**Classification:** Project Working Document — Not an Official SERVE Document

---

# 1. Executive Summary

This document defines the preliminary business process assessment and proposed process models for SERVE Digital, an independent proposal for a business registration and verification platform.

Its purpose is to establish a clear operational model before the definition of detailed product requirements and technical implementation.

The document covers the following process areas:

1. Business registration.
2. Application completeness checking and correction.
3. Business record verification and duplicate detection.
4. Application review and authorised decision-making.
5. Registration completion and certificate issuance.
6. Amendments to existing business records.
7. Business information verification and search.
8. Operational reporting and audit.

The document uses two process perspectives:

- **AS-IS:** how the processes are currently performed. These workflows remain subject to verification through authorised access to procedures, stakeholder interviews and system walkthroughs.
- **TO-BE:** proposed future workflows designed to improve consistency, traceability, access control and operational efficiency.

The proposed processes do not establish new legal powers, change existing approval authorities or assume that every service requires the same procedure. Applicable legal requirements and authorised institutional procedures must determine the final workflow.

## 1.1 Objectives

The objectives are to:

- Identify the actors involved in business registration and related services.
- Define process boundaries, inputs, activities, decisions and outputs.
- Establish consistent handling of incomplete applications and corrections.
- Separate administrative processing, technical validation and legally authorised decisions.
- Define how business records and their histories should be maintained.
- Identify the business rules requiring legal or institutional confirmation.
- Provide traceable inputs for the Institutional Requirements Register, Gap Analysis and PRD.

## 1.2 Modelling Principles

The proposed processes follow these principles:

1. One authoritative business record for each legally distinct registered business, subject to the confirmed registration rules.
2. Separate application processing from the authoritative business record.
3. Explicit responsibility for each action and decision.
4. No legally effective approval without the required authority.
5. Traceable corrections, amendments and status changes.
6. Consistent treatment of applications across authorised offices.
7. Controlled access to personal, commercial and confidential information.
8. No automatic rejection or approval solely because of a technical condition unless explicitly authorised by applicable rules.
9. Configurable process rules with effective dates where rules legitimately change.
10. No production integration or migration without institutional approval.

---

# 2. Scope and Process Architecture

## 2.1 Process Scope

The proposed process architecture covers the operational lifecycle from the initiation of a business service request to its authorised completion and retention of the relevant records.

The initial scope includes:

- Registration of a new business.
- Submission and validation of supporting documents.
- Review and decision-making.
- Registration record creation or activation.
- Authorised certificate or document issuance.
- Amendments to existing records.
- Search and verification.
- Audit and reporting.

Renewals, suspensions, cancellations, dissolution-related matters, appeals and external licensing procedures must be included only after their applicability, legal basis and responsible authorities have been confirmed.

## 2.2 Process Hierarchy

| Process ID | Process name | Classification |
|---|---|---|
| BP-01 | New Business Registration | Core business process |
| BP-02 | Application Completeness and Correction | Supporting operational process |
| BP-03 | Business Record Verification and Duplicate Detection | Control process |
| BP-04 | Application Review and Decision | Core business process |
| BP-05 | Registration Completion and Certificate Issuance | Core business process |
| BP-06 | Amendment of Existing Business Records | Core business process |
| BP-07 | Business Information Search and Verification | Service process |
| BP-08 | Audit, Reporting and Operational Oversight | Governance process |

## 2.3 Relationship Between Processes

BP-01 orchestrates the overall registration journey. During processing, it may invoke BP-02 when information is incomplete, BP-03 to check for potential duplicate records, BP-04 for authorised review and decision-making, and BP-05 after the necessary approval.

BP-06 handles subsequent changes to an existing registration. BP-07 supports authorised searches and verification requests. BP-08 provides oversight across the other processes.

These are proposed logical relationships. The actual order and applicability of activities must be confirmed for each registration type.

---

# 3. Business Actors and Responsibilities

The following roles represent proposed functional responsibilities. They do not imply that SERVE currently uses these exact job titles.

| Actor | Proposed responsibilities | Important restrictions |
|---|---|---|
| Applicant or authorised representative | Submits information, provides supporting documents and responds to correction requests | May access only permitted application information |
| Registration Officer | Captures or checks application information and supporting documentation | Must not approve beyond delegated authority |
| Database or Registry Officer | Maintains authorised business records and performs permitted record operations | Changes must be attributable and auditable |
| Reviewing Officer | Examines completeness, consistency and compliance with applicable requirements | Recommendation is distinct from final approval |
| Authorised Decision-Maker | Approves or rejects applications within delegated authority | Must act within applicable legal and institutional powers |
| Certificate Issuing Officer or Service | Produces authorised documents following the required decision | Must not issue documents before the required approval |
| Municipal or Branch Supervisor | Oversees assigned office operations and escalations | Access must respect office and record permissions |
| Central Administration | Manages authorised cross-office operations and configuration | Privileged actions must be controlled and audited |
| Auditor or Compliance Officer | Reviews authorised records, decisions and audit evidence | Read access does not automatically confer modification rights |
| System Administrator | Maintains technical infrastructure, configuration and system availability | Technical administration does not confer business decision authority |

## 3.1 Separation of Duties

The proposed platform should support separation of duties where required by institutional policy.

For example, the person who captures an application should not automatically acquire authority to approve it. Likewise, the person responsible for administering user accounts should not automatically receive authority to make business registration decisions.

The precise segregation rules, including any permitted exceptions, must be approved by SERVE.

## 3.2 Responsibility Matrix

Legend:

- **R:** Responsible for performing the activity.
- **A:** Accountable for the outcome or decision.
- **C:** Consulted.
- **I:** Informed.

| Activity | Registration Officer | Reviewer | Decision-Maker | Registry Officer | Supervisor |
|---|---|---|---|---|---|
| Receive application | R | I | I | I | I |
| Check completeness | R | C | I | C | I |
| Request corrections | R | C | I | I | I |
| Perform substantive review | C | R | C | C | I |
| Recommend an outcome | I | R | C | I | I |
| Make authorised decision | I | C | A/R | I | I |
| Complete the registration record | C | I | I | R | A where applicable |
| Issue authorised document | R where assigned | I | I | R where assigned | A where required |
| Resolve operational escalation | C | C | C | C | A/R |

This matrix is a starting point. Final responsibility assignments must reflect the legally authorised institutional structure and may differ by process or business type.

---

# 4. AS-IS Process Assessment

## 4.1 Current-State Evidence Limitations

Public information confirms that SERVE publishes business registration information and forms, and that RegiNet was introduced as a centralised business registration database.

However, public sources do not provide sufficient evidence to reconstruct the full internal sequence of registration activities, the current approval hierarchy, all exception paths or the complete system implementation.

Consequently, the AS-IS process models below are investigation templates rather than verified descriptions of current operations.

## 4.2 AS-IS Registration Process — Investigation Model

The following sequence represents a set of activities to validate during authorised discovery. It must not be interpreted as a confirmed description of RegiNet or SERVE's internal procedures.

```mermaid
flowchart TD
    A[Applicant prepares registration request]
    B[Application submitted through an authorised channel]
    C[Staff receive and check application]
    D{Information complete?}
    E[Applicant provides corrections]
    F[Application reviewed]
    G{Decision reached?}
    H[Registration information recorded]
    I[Certificate or other output issued, where applicable]
    J[Application or service completed]

    A --> B --> C --> D
    D -- No --> E --> C
    D -- Yes --> F --> G
    G -- Approved --> H --> I --> J
    G -- Rejected --> J
```

**Validation required:** The current process may involve additional steps, different actors, manual records, external authorities, multiple approvals or different service channels. These must be documented through interviews and process walkthroughs.

## 4.3 AS-IS Investigation Questions

For each activity, investigators should establish:

- Who performs it?
- Which system, form or register is used?
- What information is required?
- What determines whether the activity can proceed?
- How are exceptions handled?
- What evidence is retained?
- Who authorises the next step?
- How is the applicant informed?
- How is the final outcome recorded?
- Which legal or procedural rule governs the activity?

The answers should be captured in a process inventory and linked to the evidence register in Document 01.

---

# 5. TO-BE Process 01 — New Business Registration

## 5.1 Purpose

Define a controlled and traceable workflow for receiving, checking, reviewing and completing a new business registration application.

## 5.2 Trigger

An applicant or authorised representative initiates a request to register a business through a channel approved by SERVE.

## 5.3 Preconditions

- The applicable business type and registration procedure are defined.
- The required form and supporting-document checklist are approved.
- The relevant roles and decision authorities are configured.
- The system can identify and track the application.
- Any mandatory external validation arrangements are established.

## 5.4 Proposed Workflow

```mermaid
flowchart TD
    A[Start registration request]
    B[Select applicable business type]
    C[Capture applicant and business information]
    D[Attach required supporting documents]
    E[Validate required fields and documents]
    F{Submission complete?}
    G[Save draft or request missing information]
    H[Submit application]
    I[Assign case reference]
    J[Check for potential duplicate records]
    K{Potential duplicate found?}
    L[Refer for authorised review]
    M[Conduct substantive review]
    N{Further information required?}
    O[Return application for correction]
    P[Prepare recommendation]
    Q[Authorised decision-maker reviews case]
    R{Approved?}
    S[Record rejection and reasons]
    T[Complete authorised registration record]
    U[Issue authorised certificate or output]
    V[Notify applicant and close case]
    W[End]

    A --> B --> C --> D --> E --> F
    F -- No --> G
    G --> C
    F -- Yes --> H --> I --> J --> K
    K -- Yes --> L --> M
    K -- No --> M
    M --> N
    N -- Yes --> O --> C
    N -- No --> P --> Q --> R
    R -- No --> S --> V
    R -- Yes --> T --> U --> V
    V --> W
```

This diagram illustrates the proposed logical workflow. The implementation must define the precise status transitions and the conditions under which an application may return to an earlier activity.

## 5.5 Detailed Process Steps

| Step | Activity | Responsible role | System output or evidence |
|---|---|---|---|
| 1 | Initiate a new registration request | Applicant or Registration Officer | Draft application |
| 2 | Select the applicable business type | Applicant or Registration Officer | Business type recorded |
| 3 | Capture applicant and business details | Registration Officer or authorised user | Structured application data |
| 4 | Attach supporting documents | Applicant or Registration Officer | Document records |
| 5 | Validate required fields and checklist items | System and Registration Officer | Validation results |
| 6 | Submit the application | Authorised submitting user | Submission timestamp and case reference |
| 7 | Assign the case to an appropriate queue or officer | System or authorised supervisor | Assignment history |
| 8 | Search for potential duplicate records | System and authorised officer | Match results and review outcome |
| 9 | Review the application against applicable requirements | Reviewing Officer | Review findings |
| 10 | Request corrections where required | Authorised officer | Correction request and deadline, if applicable |
| 11 | Prepare a recommendation | Reviewing Officer | Recommendation and supporting rationale |
| 12 | Make the authorised decision | Decision-Maker | Decision, reasons and decision timestamp |
| 13 | Complete the registration record | Authorised Registry Officer or service | Updated authoritative business record |
| 14 | Issue the authorised certificate or output | Authorised officer or service | Issuance record and document reference |
| 15 | Notify the applicant and complete the case | Assigned officer or service | Notification and closure record |

The assignment of each activity to a particular role must be confirmed before implementation.

## 5.6 Business Rules

| Rule ID | Proposed rule | Validation requirement |
|---|---|---|
| BR-REG-001 | Each submitted application must receive a unique internal case reference. | Confirm numbering and reference conventions. |
| BR-REG-002 | Mandatory fields and documents must be defined for each applicable business type. | Validate against approved forms and law. |
| BR-REG-003 | Submission must preserve the submitted information and timestamp. | Confirm records-management requirements. |
| BR-REG-004 | Potential duplicate matches must be reviewed according to approved procedures. | Define matching criteria and escalation rules. |
| BR-REG-005 | A recommendation must not be treated as a legally effective decision. | Confirm decision authority and required evidence. |
| BR-REG-006 | Registration completion must occur only after the required authorisation. | Confirm legal process and effective decision point. |
| BR-REG-007 | Official documents must be issued only when the applicable conditions are satisfied. | Confirm certificate authority and issuance rules. |
| BR-REG-008 | Rejected applications must retain the decision and its authorised reasons. | Confirm disclosure and retention requirements. |
| BR-REG-009 | Changes to submitted information must be traceable. | Define permitted edits, resubmission and versioning. |
| BR-REG-010 | A case must not be closed while mandatory completion steps remain outstanding. | Define closure criteria for each service. |

## 5.7 Alternative Outcomes

The system should explicitly handle the following scenarios:

- Incomplete application.
- Unsupported business type or service request.
- Potential duplicate record.
- Information requiring external confirmation.
- Request for additional supporting documents.
- Applicant correction or resubmission.
- Rejection by an authorised decision-maker.
- Withdrawal, where permitted.
- Technical failure during submission or decision recording.
- Certificate issuance failure after approval.

The legal and operational consequences of each scenario must be specified before production implementation.

---

# 6. TO-BE Process 02 — Application Completeness and Correction

## 6.1 Purpose

Provide a consistent method for identifying missing or incorrect information and allowing authorised corrections without losing the history of the application.

## 6.2 Proposed Workflow

```mermaid
flowchart TD
    A[Application submitted]
    B[Check required information and documents]
    C{Complete?}
    D[Record missing items or discrepancies]
    E[Authorise correction request]
    F[Notify applicant or representative]
    G[Receive corrected information]
    H[Validate corrections]
    I{Resolved?}
    J[Escalate or issue another request]
    K[Return application to review queue]
    L[Continue registration process]

    A --> B --> C
    C -- Yes --> K
    C -- No --> D --> E --> F --> G --> H --> I
    I -- No --> J --> F
    I -- Yes --> K --> L
```

## 6.3 Process Controls

- Each correction request must identify the missing information or discrepancy.
- The system should record who issued the request and when.
- Deadlines must be applied only where authorised rules define them.
- Resubmitted information must be linked to the original application.
- Previous submissions and correction requests must remain traceable.
- The application must return to the correct review stage after correction.
- Any time limits, expiry rules or consequences of non-response must be based on validated requirements.

## 6.4 Expected Outputs

- A complete application ready for review; or
- An unresolved case requiring further action under the approved procedure.

---

# 7. TO-BE Process 03 — Business Record Verification and Duplicate Detection

## 7.1 Purpose

Reduce the risk of creating inconsistent or duplicate business records while preserving the authority of the designated officer to resolve ambiguous matches.

## 7.2 Proposed Workflow

1. Receive an application or record-change request.
2. Search for an existing official registration identifier, where available.
3. Search relevant business names and other approved matching attributes.
4. Apply defined exact-match and potential-match rules.
5. Display only the information permitted for the user's role.
6. Refer ambiguous results for authorised review.
7. Record the review outcome and rationale.
8. Continue processing only when the applicable duplicate-control requirements are satisfied.

## 7.3 Matching Principles

The proposed platform may support:

- Exact registration-number matching.
- Exact or normalised business-name matching.
- Similar-name detection.
- Matching on other approved attributes.
- Identification of possible historical or duplicate records.

Similarity results must not automatically establish that two records represent the same legal entity.

The system should distinguish between:

- Confirmed exact identifier match.
- Potential duplicate.
- Confirmed separate businesses.
- Confirmed duplicate requiring authorised resolution.
- Unresolved match requiring further investigation.

## 7.4 Controls

- Record matching criteria must be documented and testable.
- Users must be able to inspect the evidence supporting a match, subject to access permissions.
- Any merge, correction or duplicate resolution must require the appropriate authority.
- Original identifiers and source references must be retained where required.
- Duplicate detection outcomes must be auditable.
- Automated matching must not silently overwrite an existing authoritative record.

---

# 8. TO-BE Process 04 — Application Review and Authorised Decision

## 8.1 Purpose

Separate administrative completeness checks, substantive review, recommendations and legally authorised decisions.

## 8.2 Proposed Workflow

```mermaid
flowchart TD
    A[Application ready for review]
    B[Reviewer examines requirements and evidence]
    C{Additional information required?}
    D[Return for correction]
    E[Record review findings]
    F[Prepare recommendation]
    G[Submit to authorised decision-maker]
    H[Verify decision authority and case evidence]
    I{Decision}
    J[Record approval]
    K[Record rejection and reasons]
    L[Return for further review if permitted]
    M[Continue to registration completion]
    N[Notify applicant and retain decision]

    A --> B --> C
    C -- Yes --> D
    C -- No --> E --> F --> G --> H --> I
    I -- Approve --> J --> M
    I -- Reject --> K --> N
    I -- Further review --> L --> B
    D --> B
```

## 8.3 Decision Controls

Every authorised decision should capture, as applicable:

- Application reference.
- Decision outcome.
- Decision-maker identity.
- Decision date and time.
- Applicable rule or legal basis.
- Reasons and supporting notes.
- Conditions or limitations, where legally permitted.
- References to the relevant evidence.
- Subsequent actions required.

The platform must not allow users to impersonate another decision-maker or modify a completed decision without a traceable, authorised correction process.

Where a decision must be reconsidered, reversed or corrected, the system should preserve the original decision and record the subsequent action according to approved rules.

---

# 9. TO-BE Process 05 — Registration Completion and Certificate Issuance

## 9.1 Purpose

Ensure that an approved application is translated into an accurate authoritative business record and that any official document is issued only under the applicable authority.

## 9.2 Proposed Workflow

1. Receive the approved application and decision record.
2. Validate that all mandatory completion conditions have been satisfied.
3. Create or update the authoritative business registration record.
4. Assign or confirm the official registration identifier according to approved rules.
5. Validate the information to appear on the certificate or official document.
6. Generate the approved document using the authorised template.
7. Record the document reference, issuance date and issuing authority.
8. Store the document securely and associate it with the relevant business and case.
9. Notify the applicant through an authorised channel.
10. Close the application when all required activities have been completed.

## 9.3 Required Controls

- Internal database identifiers must be distinguished from official registration numbers.
- Official numbering must follow the applicable institutional rules.
- Issued documents must be linked to the relevant business record and decision.
- Document templates must be controlled and versioned.
- Reissuance, correction, cancellation and revocation must follow approved procedures.
- Certificate verification must not expose restricted information.
- A failed document-generation operation must not silently create duplicate official documents.
- Technical retries must be idempotent and must not create duplicate legal or financial effects.

---

# 10. TO-BE Process 06 — Amendment of Existing Business Records

## 10.1 Purpose

Provide a controlled workflow for changes to an existing registered business without losing the historical record of previously valid information.

## 10.2 Scope

Potential amendment categories include:

- Business name.
- Registered address.
- Ownership or shareholder information.
- Representatives or authorised persons.
- Business activities.
- Other attributes permitted to be amended under the applicable rules.

The permitted categories, required evidence and approval conditions must be validated for each business type.

## 10.3 Proposed Workflow

```mermaid
flowchart TD
    A[Receive amendment request]
    B[Identify existing business record]
    C[Check requester authority]
    D[Validate requested change and supporting evidence]
    E{Complete and valid?}
    F[Request correction or further evidence]
    G[Review and decide]
    H{Approved?}
    I[Record rejection and reasons]
    J[Apply authorised amendment]
    K[Preserve change history and effective date]
    L[Issue updated document if required]
    M[Notify applicant and close case]

    A --> B --> C --> D --> E
    E -- No --> F --> D
    E -- Yes --> G --> H
    H -- No --> I --> M
    H -- Yes --> J --> K --> L --> M
```

## 10.4 Historical Integrity

Where an amendment is approved, the platform should preserve sufficient history to establish:

- The previous value.
- The new value.
- The effective date, where applicable.
- The date the change was recorded.
- The person or process that performed the change.
- The authorising decision and supporting evidence.

The platform should distinguish the effective date of a legal change from the timestamp when the system recorded it.

This is particularly important where a change is legally effective from a date different from its entry into the platform.

---

# 11. TO-BE Process 07 — Business Information Search and Verification

## 11.1 Purpose

Enable authorised users to retrieve reliable business information for operational and verification purposes.

## 11.2 Proposed Workflow

1. User authenticates.
2. System determines the user's permissions and applicable record-access scope.
3. User searches using permitted criteria.
4. System returns matching records and clearly identifies uncertain matches.
5. User opens an authorised record.
6. System displays only the fields permitted for that user and purpose.
7. If an official verification output is requested, the system applies the approved verification procedure.
8. The relevant access or transaction is logged according to policy.

## 11.3 Search Capabilities to Evaluate

- Official registration number.
- Business name.
- Business type.
- Registration status.
- Municipality or registered location.
- Other authorised identifiers.
- Exact and partial matching.
- Potential duplicate identification.

## 11.4 Access and Disclosure Controls

The platform must distinguish between internal staff search, management reporting, auditor access and public verification.

Public availability of a business's registration status does not automatically imply that personal details, ownership information, supporting documents or internal decision records may be disclosed.

The legal basis and permitted fields for each access channel must be confirmed before implementation.

---

# 12. TO-BE Process 08 — Audit, Reporting and Operational Oversight

## 12.1 Purpose

Provide management with reliable operational information and enable authorised examination of important actions and decisions.

## 12.2 Reporting Areas

Subject to data availability and approved definitions, the system may provide reports covering:

- Applications received by period.
- Applications by business type.
- Applications by municipality or office.
- Applications by processing status.
- Average and percentile processing times.
- Backlog and overdue cases, where deadlines apply.
- Correction and resubmission rates.
- Approved and rejected applications.
- Record-quality exceptions.
- Certificate issuance and revocation events.
- User and access-control administration.
- Audit and security events.

## 12.3 Audit Requirements

Audit events should capture relevant actions, including:

- Application creation and submission.
- Assignment and reassignment.
- Changes to application information.
- Document upload or replacement.
- Review and correction requests.
- Recommendations and decisions.
- Registration record creation and amendment.
- Certificate issuance and revocation.
- Changes to roles and permissions.
- Administrative configuration changes.

Audit records should be protected against unauthorised alteration. Access to audit information must itself be controlled and, where appropriate, logged.

## 12.4 Reporting Controls

- Each report must have a documented definition.
- Figures must be traceable to an authoritative data source.
- Reporting permissions must reflect the sensitivity of the information.
- Exports must be restricted and logged where required.
- Processing-time calculations must use approved start and end events.
- Historical reports must account for corrections, cancelled cases and changes in status.
- Management indicators must not be treated as evidence of performance until their data quality and baseline have been validated.

---

# 13. Proposed Application Lifecycle and Status Model

The following status model is a starting point for the PRD. Not every status will apply to every service.

| Status | Meaning | Typical transition |
|---|---|---|
| Draft | Application is being prepared | Submitted |
| Submitted | Application has been formally received | Completeness checking |
| Completeness Check | Required fields and documents are being checked | In Review or Returned for Correction |
| Returned for Correction | Additional or corrected information is required | Resubmitted |
| In Review | Substantive assessment is underway | Awaiting Decision or Returned for Correction |
| Awaiting Decision | The case is ready for an authorised decision | Approved or Rejected |
| Approved | Required decision has been recorded | Registration Completion |
| Rejected | An authorised rejection has been recorded | Closed or another permitted action |
| Registration Completion | Authorised changes are being applied to the authoritative record | Document Issuance or Closed |
| Document Issuance | An authorised output is being generated or issued | Closed |
| Closed | Required activities are complete | Reopening only through an authorised procedure |

Additional statuses such as Withdrawn, Suspended, Cancelled or Expired must be introduced only where applicable rules and process requirements have been confirmed.

## 13.1 State Transition Controls

The system should enforce valid status transitions rather than allowing users to select any status at any time.

Each transition should define:

- Permitted source status.
- Permitted destination status.
- Required user role.
- Preconditions.
- Required data or documents.
- Required reason or decision.
- Audit event.
- Permitted reversal or correction procedure.

---

# 14. Business Process Exceptions

The process models must explicitly accommodate operational exceptions.

| Exception | Proposed handling |
|---|---|
| Incomplete application | Record missing items and follow the approved correction procedure |
| Possible duplicate business | Refer to an authorised review process |
| Conflicting information | Record the discrepancy and request appropriate evidence |
| Applicant disputes a decision | Follow the legally applicable review or appeal process, if one exists |
| Officer lacks decision authority | Prevent the action and refer the case to an authorised role |
| External service unavailable | Apply an approved retry or manual-contingency procedure |
| Document generation fails | Preserve the approved decision and safely retry document generation |
| Incorrect registration data discovered | Use an authorised correction process that preserves history |
| User account is suspended | Prevent further access and record relevant security events |
| Application is abandoned | Apply only the authorised expiry, withdrawal or closure rules |
| Record access is denied | Display a suitable response without exposing restricted information |
| Technical failure during a transaction | Maintain data consistency and avoid duplicate business effects |

The detailed exception-handling rules will be developed during the PRD and technical design phases.

---

# 15. Non-Functional Business Controls

The proposed workflows imply the following operational controls.

## 15.1 Traceability

Every important application action, decision and authorised record change must be attributable to a user or system process.

## 15.2 Data Integrity

Business identifiers, required relationships and critical fields must be protected by appropriate validation and database constraints.

## 15.3 Access Control

Access must be based on assigned roles, authorised responsibilities and applicable record scope.

## 15.4 Reliability

Failed operations must be recoverable without creating duplicate registrations, decisions or certificates.

## 15.5 Security

Authentication, access controls, secure document handling, protected audit records and operational monitoring must be defined in the technical design.

## 15.6 Usability

Forms and workflows should support staff in identifying missing information, understanding case status and completing assigned tasks.

## 15.7 Configurability

Where appropriate, approved checklists, templates and workflow parameters should be configurable without requiring uncontrolled changes to application code.

Configuration must not allow administrators to override legal requirements or grant themselves business-decision authority.

---

# 16. Business Process Performance Indicators

The following indicators are proposed for establishing a future baseline. Targets must be set after operational measurement and institutional agreement.

| Indicator | Definition |
|---|---|
| Application completeness rate | Percentage of submitted applications passing the initial completeness check |
| First-pass completeness rate | Percentage of applications not requiring a correction request |
| Processing time | Elapsed time between approved start and end events for a defined service |
| Backlog | Number of open applications at a specified point in time |
| Overdue cases | Number of cases exceeding an applicable, authorised deadline |
| Correction rate | Percentage of applications returned for correction |
| Duplicate-resolution rate | Percentage of potential duplicate cases with a documented outcome |
| Decision traceability | Percentage of applicable decisions with required decision evidence |
| Certificate accuracy | Percentage of sampled issued documents without identified errors |
| Record completeness | Percentage of required business-record fields populated correctly |
| Audit coverage | Percentage of designated critical actions with the required audit evidence |

Performance reports should distinguish elapsed calendar time from staff processing time where meaningful. They should also identify pauses awaiting applicant responses or external information rather than attributing all elapsed time to staff processing.

---

# 17. Business Process Validation Plan

Before the TO-BE models are approved, the following validation activities should be completed.

### 17.1 Process Owner Review

Confirm the actual actors, responsibilities, decision authorities, escalation paths and permitted exceptions.

### 17.2 Legal Review

Verify each proposed decision point and business rule against applicable legislation and approved procedures.

### 17.3 Operational Walkthrough

Walk through representative registration, correction, amendment and verification cases with authorised staff.

### 17.4 Data and System Review

Confirm the actual information captured, identifiers used, system capabilities and existing recordkeeping arrangements.

### 17.5 Exception Review

Test how incomplete applications, potential duplicates, disputed information, technical failures and rejected applications are handled.

### 17.6 Approval

Obtain approval from the designated institutional business owner and relevant legal and technical reviewers before treating the proposed process model as an authoritative target.

---

# 18. Acceptance Criteria

This document is ready to support detailed requirements development when:

- [ ] Core business process areas have been identified.
- [ ] AS-IS assumptions and evidence limitations are explicit.
- [ ] Proposed TO-BE workflows have been documented.
- [ ] Roles and separation-of-duties requirements are identified.
- [ ] Key decision points and exceptions are documented.
- [ ] Application statuses and transitions have been proposed.
- [ ] Business rules requiring legal validation are registered.
- [ ] Audit, reporting and performance requirements are identified.
- [ ] Process owners and approval authorities are identified or marked as unresolved.
- [ ] Outstanding validation activities are recorded.
- [ ] The document is reviewed before being treated as an approved institutional baseline.

---

# 19. Dependencies and Next Steps

This document builds on **SD-DOC-01 — AS-IS Current State Assessment**.

The next document should be:

**SD-DOC-03 — Institutional and Legal Requirements Register**

That register will identify the legal and institutional requirements that govern the processes described here. It will distinguish verified legal obligations from proposed operational controls and questions requiring authoritative interpretation.

Once the legal and institutional requirements have been established, the project can perform a defensible gap analysis and translate the approved business needs into the Product Requirements Document.

---

# 20. Conclusion

The proposed business process model establishes a structured starting point for the SERVE Digital platform.

Its central principle is that an application, an authorised decision and an authoritative business registration record are distinct concepts. Maintaining these distinctions supports traceability, controlled approvals, accurate records and reliable reporting.

The models in this document are proposals, not claims about SERVE's current internal procedures. They must be validated against actual workflows, applicable law, institutional authority and existing system capabilities before implementation.

**Document status:** Version 0.1 — Proposed business process model, pending institutional and legal validation.
