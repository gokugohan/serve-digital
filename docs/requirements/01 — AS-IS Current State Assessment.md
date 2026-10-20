# SERVE DIGITAL
## 01 — AS-IS Current State Assessment

**Project:** SERVE Digital — Business Registration and Verification Platform  
**Institution:** Serviço de Registo e Verificação Empresarial, Instituto Público (SERVE, I.P.)  
**Document ID:** SD-DOC-01  
**Version:** 0.1 — Initial Assessment Draft  
**Status:** Draft for Research and Institutional Validation  
**Prepared:** 20 October 2026  
**Classification:** Project Working Document — Not an Official SERVE Document

---

## Document Control

| Field | Description |
|---|---|
| Document owner | Independent project proposer |
| Business owner | To be designated by SERVE, I.P. |
| Technical owner | To be designated |
| Review authority | To be confirmed by SERVE, I.P. |
| Review status | Pending institutional validation |
| Related documents | Business Process Models, Institutional and Legal Requirements Register, Gap Analysis, PRD, Technical Design |

### Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 20 October 2026 | Initial assessment based on publicly available information |
| 0.2 | To be determined | Update following stakeholder interviews and document review |
| 1.0 | To be determined | Baseline approved by the authorised project stakeholders |

---

# 1. Executive Summary

SERVE, I.P. is Timor-Leste's public institution responsible for business registration and related business verification functions. Its official website provides information about business types, registration requirements, application forms, certificates and statistical information.

On 16 December 2024, SERVE, I.P. launched RegiNet, a business registration database system. The launch announcement published by SERVE described the system as an important step towards modernising business registration and data management.

A subsequent account published by the PROSIVU programme in June 2025 described RegiNet as a centralised digital system that enabled staff in branch offices to access business information online and improved the process of searching for and managing registration data.

Sources:
- SERVE, I.P., [RegiNet system launch announcement](https://serve.gov.tl/2024/12/18/servei-p-launch-reginet-system/).
- PROSIVU, [RegiNet: A Turning Point for Timor-Leste's Business Registration System](https://www.prosivu.tl/featured-stories/reginet-a-turning-point-for-timor-lestes-business-registration-system/).
- SERVE, I.P., [Official website](https://serve.gov.tl/).

This assessment establishes a preliminary understanding of the publicly documented operating environment and identifies the information required before proposing changes to existing systems or operational procedures.

The assessment does **not** conclude that RegiNet is inadequate or that it should be replaced. Its published benefits indicate that the existing platform addresses important operational needs. Any future proposal must therefore establish its value through verified requirements, stakeholder consultation, technical evidence and a comparison of feasible alternatives.

SERVE Digital is a working name for an independent software proposal. It is not an officially approved SERVE initiative.

## 1.1 Purpose

The purpose of this document is to:

1. Establish an initial baseline of SERVE's publicly documented business registration and information-management environment.
2. Identify known systems, services and publicly visible operational processes.
3. Distinguish confirmed information from assumptions and unknowns.
4. Identify operational, legal, organisational and technical questions requiring investigation.
5. Establish the evidence needed to produce accurate business process models.
6. Provide the foundation for the subsequent requirements analysis and Product Requirements Document (PRD).

## 1.2 Assessment Principles

The assessment follows these principles:

- **Evidence-based:** conclusions must be supported by reliable sources or documented stakeholder findings.
- **Institution-led:** SERVE retains authority over its business processes, records, systems and operational decisions.
- **No premature replacement decision:** existing systems must be assessed before any replacement recommendation.
- **Legal compliance:** business rules must reflect applicable Timor-Leste legislation and authorised institutional procedures.
- **Data protection:** personal and business information must be handled according to applicable legal and institutional requirements.
- **Traceability:** every significant finding should be linked to its source, validation status and resulting requirement.
- **Incremental delivery:** proposed improvements should be prioritised according to demonstrated needs and feasibility.

---

# 2. Scope of Assessment

## 2.1 In Scope

This initial assessment covers the following areas:

1. Institutional context and publicly described responsibilities.
2. Publicly documented business registration services.
3. Publicly documented registration data-management arrangements.
4. The introduction of RegiNet and its reported operational benefits.
5. Publicly visible application forms and information services.
6. Preliminary business process areas requiring validation.
7. Potential information-management and operational risks to investigate.
8. Stakeholders, evidence requirements and next steps.

## 2.2 Out of Scope

The following activities are not included at this stage:

- Accessing RegiNet without explicit authorisation.
- Inspecting internal systems, databases, APIs or infrastructure without permission.
- Copying proprietary source code, interfaces, configurations or confidential documentation.
- Making changes to existing production systems.
- Importing actual business registration records.
- Making legally binding interpretations of legislation.
- Declaring existing processes defective without evidence.
- Recommending production deployment or migration before a feasibility assessment.

Any prototype developed during this phase must use synthetic data or other data expressly authorised for that purpose.

---

# 3. Institutional and Operational Context

## 3.1 Institutional Context

SERVE, I.P. operates within Timor-Leste's business registration environment. Publicly available information identifies services relating to business registration, business types, registration documentation, certificates, changes to existing registrations and business activity-related procedures.

The precise division of responsibilities between SERVE and other competent authorities must be confirmed against current legislation and institutional procedures before the proposed system's business rules are finalised.

The assessment must distinguish between:

- Business registration.
- Verification of registered business information.
- Changes to business registration records.
- Business activity authorisation or licensing.
- Certificate and other official document issuance.
- Matters requiring referral to another competent authority.

These activities must not automatically be treated as one legal process merely because they may be supported by the same software platform.

## 3.2 Publicly Documented Business Types

SERVE's public website identifies six business types:

1. Sole trader or sole proprietorship.
2. Unipessoal, Lda. — single-shareholder limited liability company.
3. Lda. — limited liability company.
4. S.A. — joint-stock company.
5. R.P. — permanent representation or foreign branch.
6. E.P. — public enterprise.

The exact legal terminology, classifications, eligibility conditions and applicable requirements must be validated against the current legislation and official registration procedures.

## 3.3 Publicly Visible Services

The SERVE website publishes information and forms associated with:

- New business registrations.
- Renewals.
- Alterations and changes.
- Adding business activities.
- Powers of attorney.
- Certificates and company documentation.
- Public business registration statistics.

These publications demonstrate that multiple business service types exist. They do not, by themselves, establish the complete internal workflow, approval hierarchy, document-validation process or current implementation of each service.

## 3.4 Preliminary Service Inventory

| Service area | Public evidence | Outstanding questions |
|---|---|---|
| New registration | Registration forms and requirements are published | How are applications received, validated, reviewed and approved internally? |
| Renewal | A renewal form is published | Which registration types require renewal, and under what rules? |
| Alterations | A form for changes is published | Which changes require review, supporting evidence or formal approval? |
| Additional business activities | A relevant form is published | How is the activity classification validated and authorisation handled? |
| Certificates | Certificate and company-document information is published | How are certificates generated, numbered, issued, corrected and revoked? |
| Business verification | Public information describes verification-related responsibilities | Which verification services are available, and what access restrictions apply? |
| Statistical reporting | Public registration statistics are displayed | Which internal reports exist, and how are figures calculated and reconciled? |

**Assessment:** The public evidence is sufficient to define areas for investigation, but not to document the complete current-state business processes.

---

# 4. Current Information Management Environment

## 4.1 RegiNet

SERVE publicly announced the launch of RegiNet in December 2024. The announcement described it as a database system for recording business registration data.

The PROSIVU programme's June 2025 account reported that, before RegiNet, SERVE relied on Microsoft Excel and Access to store and organise registration information. The same account described RegiNet as providing centralised data access, online access for branch offices and more efficient information searches.

These reports provide evidence of a transition from fragmented file-based data management towards a centralised digital registration database.

However, publicly available descriptions do not establish RegiNet's complete technical architecture, database schema, source-code ownership, API availability, export capabilities, security configuration, disaster recovery arrangements or integration interfaces.

Those matters remain unverified.

## 4.2 Existing-System Assessment Requirements

If SERVE authorises a formal assessment, the following areas should be investigated.

| Area | Information to establish |
|---|---|
| System ownership | Legal and contractual ownership, support responsibilities and licensing arrangements |
| Business functionality | Supported registration types, record changes, searches, reports and other operations |
| Data model | Main record types, identifiers, relationships, constraints and historical records |
| User management | User accounts, roles, permissions, office assignments and account lifecycle |
| Workflow | Whether applications, reviews, decisions and corrections are tracked as structured workflows |
| Documents | Attachment storage, document versions, certificate templates and retention rules |
| Auditability | Available history of record changes, user actions and decisions |
| Reporting | Standard reports, filters, exports and reconciliation processes |
| Integration | Existing interfaces with other authorised systems |
| Infrastructure | Hosting, environments, dependencies, monitoring and operational support |
| Security | Authentication, access control, encryption, security monitoring and incident response |
| Recovery | Backup schedules, restoration procedures, recovery objectives and test evidence |
| Data portability | Authorised export formats, data completeness, attachments and historical information |

No conclusion should be drawn about the presence or absence of these capabilities until the relevant evidence has been reviewed.

## 4.3 Existing-System Position

RegiNet must be treated as the existing operational system unless SERVE formally establishes otherwise.

The independent proposal should evaluate at least three options:

1. **Improve the existing platform:** address verified gaps through authorised enhancements.
2. **Extend or integrate:** develop complementary functionality while retaining RegiNet for its existing responsibilities.
3. **Replace through a controlled transition:** consider a new platform only if evidence demonstrates sufficient business, technical, legal and economic justification.

The assessment must not assume that replacement is the preferred option.

---

# 5. Preliminary Current-State Business Process Inventory

The following inventory identifies processes that should be documented during discovery. These are investigation targets, not confirmed descriptions of the internal workflow.

## 5.1 New Business Registration

The assessment should establish:

- How applicants initiate registration.
- Which application forms and supporting documents are required for each business type.
- How identity and submitted information are verified.
- How business names and potential duplicate records are checked.
- How incomplete applications are handled.
- Which roles perform review and approval.
- How the final registration number is assigned.
- How official certificates or other outputs are issued.
- How rejected, withdrawn or corrected applications are recorded.

## 5.2 Changes to Existing Business Records

The assessment should determine how SERVE handles changes to:

- Business names.
- Registered addresses.
- Owners, shareholders or representatives.
- Business activities.
- Other legally registered attributes.

For each change type, the investigation must identify the required evidence, authorisation level, effective date, historical recordkeeping and resulting documents.

## 5.3 Renewal and Business Activity Procedures

The assessment should establish the applicable legal basis, eligibility rules, submission requirements, validation steps and decision-making responsibilities for renewal and business activity-related procedures.

The system design must not introduce renewal requirements, automatic expiry rules or licensing decisions without confirmation that they apply to the relevant business type and legal process.

## 5.4 Verification and Information Requests

The investigation should determine:

- What information staff can search.
- Whether searches operate across offices.
- How records are matched when identifiers are missing or inconsistent.
- Which information may be disclosed to external requesters.
- Whether verification results are recorded.
- Which cases require escalation or additional review.

## 5.5 Certificate and Official Document Management

The assessment should establish:

- Which documents SERVE is authorised to issue.
- How document templates are approved and maintained.
- How numbers or verification references are assigned.
- Whether documents can be reissued or corrected.
- How cancellations and revocations are handled.
- How document authenticity is verified.
- Which records must be retained.

## 5.6 Reporting and Management Oversight

The assessment should document existing reporting requirements, including registration volumes, business categories, geographical distribution, processing times, application backlogs and data-quality exceptions, where these are required and available.

For each report, the investigation should establish the authoritative data source, calculation method, update frequency, permitted audience and export controls.

---

# 6. Preliminary Findings and Evidence Classification

This assessment uses three evidence classifications.

- **Confirmed from public sources:** explicitly supported by an identified public source.
- **Reported but not independently verified:** described in a published account but not validated through direct examination.
- **Unknown / requires validation:** cannot be established from the available evidence.

| ID | Finding | Classification | Evidence or action |
|---|---|---|---|
| F-001 | SERVE publishes business registration information and application forms. | Confirmed from public sources | Review the official SERVE website. |
| F-002 | RegiNet was launched on 16 December 2024. | Confirmed from public sources | SERVE's launch announcement. |
| F-003 | RegiNet was introduced as a business registration database. | Confirmed from public sources | SERVE's launch announcement. |
| F-004 | Before RegiNet, SERVE used Excel and Access for registration data management. | Reported but not independently verified | PROSIVU's published account; validate with SERVE. |
| F-005 | RegiNet supports centralised access and online access for branch offices. | Reported but not independently verified | PROSIVU's published account; validate current operation and scope. |
| F-006 | The complete internal registration workflow is documented in available public information. | Unknown; not established | Obtain authorised procedures and interview process owners. |
| F-007 | RegiNet provides a documented API and complete data export. | Unknown | Confirm with the system owner and technical operator. |
| F-008 | RegiNet has adequate audit, backup and recovery controls. | Unknown | Review authorised technical evidence and test results. |
| F-009 | A new platform would provide better value than improving RegiNet. | Not established | Conduct a comparative options and cost-benefit assessment. |
| F-010 | All published procedures reflect the latest applicable legal requirements. | Unknown | Verify legislation, effective dates and approved procedures. |

---

# 7. Risks and Questions Requiring Investigation

The following items are potential risks to investigate, not findings that the existing institution or system has failed.

| ID | Potential risk | Impact if confirmed | Required investigation |
|---|---|---|---|
| R-001 | Incomplete documentation of business processes | Incorrect requirements or workflow design | Interview process owners and review approved procedures |
| R-002 | Inconsistent interpretation of registration rules | Unequal processing outcomes | Compare legal requirements, forms and actual practice |
| R-003 | Duplicate or inconsistent business records | Incorrect searches, reporting or decisions | Review authorised data-quality reports and matching rules |
| R-004 | Insufficient historical traceability | Difficulty reconstructing prior decisions | Examine available record history and audit controls |
| R-005 | Unclear user access boundaries | Unauthorised disclosure or modification | Review roles, office-level permissions and access logs |
| R-006 | Limited data portability | Increased migration cost and transition risk | Confirm export capabilities and contractual rights |
| R-007 | Incomplete recovery procedures | Prolonged disruption or data loss | Review backup and recovery documentation and test evidence |
| R-008 | Unclear ownership of proposed changes | Delayed decisions and implementation | Identify business, technical and legal decision-makers |
| R-009 | Inadequate validation of proposed business rules | Non-compliant software behaviour | Maintain traceability to approved legal sources |
| R-010 | Premature replacement of the existing platform | Operational disruption and unnecessary expenditure | Compare improvement, integration and replacement options |

---

# 8. Stakeholder and Evidence Plan

The following stakeholders should be identified through an authorised discovery process. The titles are functional categories; the actual organisational structure and designated representatives must be confirmed.

| Stakeholder category | Information required |
|---|---|
| Executive management | Strategic objectives, institutional priorities and decision authority |
| Registration officers | Application intake, document checks, corrections and daily tasks |
| Database officers | Record creation, updates, search, data quality and reporting |
| Municipal or branch office personnel | Local operations, access requirements and cross-office coordination |
| Reviewing and approving officers | Decision criteria, approval authority and exception handling |
| Legal or compliance personnel | Applicable legislation, interpretation and records obligations |
| IT and system administrators | Architecture, hosting, identity management, security and support |
| Data protection or records personnel, where designated | Access, retention, disclosure and records-management rules |
| Relevant external authorities | Interfaces and responsibilities where processes cross institutional boundaries |

## 8.1 Evidence to Request

Subject to formal permission, the discovery process should request:

1. Current organisational mandate and applicable legal instruments.
2. Approved standard operating procedures.
3. Current application forms and document checklists.
4. Registration workflow and decision-authority documentation.
5. User-role and access-control documentation.
6. Approved reporting definitions and sample reports.
7. RegiNet user and technical documentation.
8. Data dictionary and schema documentation, where available.
9. Authorised data-export specifications and data-quality reports.
10. Security, backup, recovery and incident-response procedures.
11. Applicable records-retention and disclosure rules.
12. Relevant system support agreements and ownership arrangements.

Access to confidential material or real business records must be governed by SERVE's explicit authorisation and applicable safeguards.

---

# 9. AS-IS Validation Methodology

The preliminary assessment should be validated through the following activities.

### Activity 1 — Document Review

Review official legal instruments, approved forms, operational procedures and existing system documentation.

**Output:** evidence register and initial legal/process inventory.

### Activity 2 — Stakeholder Interviews

Interview representatives from relevant operational, management, legal and technical functions.

**Output:** validated responsibilities, process descriptions and identified pain points.

### Activity 3 — Process Walkthroughs

Observe or conduct authorised walkthroughs of representative cases, using synthetic or appropriately protected data.

Include new registrations, changes to existing records, corrections, verification requests and certificate-related procedures where applicable.

**Output:** current-state process maps, exceptions and decision points.

### Activity 4 — System and Data Assessment

If authorised, examine relevant system capabilities, record structures, data quality, access controls and operational procedures.

**Output:** system capability assessment, data-quality findings and technical constraints.

### Activity 5 — Findings Validation

Present findings to designated stakeholders for correction and confirmation.

**Output:** validated AS-IS baseline and documented unresolved issues.

### Activity 6 — Baseline Approval

Obtain review and approval from the appropriate institutional authority before treating the assessment as an official project baseline.

**Output:** approved AS-IS document, or a clearly documented independent assessment if formal approval is not granted.

---

# 10. Acceptance Criteria

The AS-IS assessment will be considered ready to support the next analysis stage when:

- [ ] Publicly supported facts have traceable sources.
- [ ] Confirmed facts are distinguished from assumptions and unknowns.
- [ ] Relevant business service types have been inventoried.
- [ ] Current-state workflows have been documented to the extent authorised evidence permits.
- [ ] Stakeholder responsibilities and decision authorities have been identified or recorded as unresolved.
- [ ] Legal and procedural uncertainties are captured in a register.
- [ ] Existing-system capabilities are described only where evidence is available.
- [ ] Potential risks are distinguished from proven deficiencies.
- [ ] Required evidence and validation activities have been assigned.
- [ ] The appropriate reviewer has confirmed the document's status and limitations.

Where access to internal procedures or RegiNet is not available, the document may be completed as a **public-source preliminary assessment**, but it must not be represented as a fully verified internal AS-IS study.

---

# 11. Deliverables and Dependencies

The completion of this document will support the following deliverables.

| Next document | Dependency on this assessment |
|---|---|
| 02 — Business Process Models | Validated process inventory, actors, decisions and exceptions |
| 03 — Institutional and Legal Requirements Register | Legal sources, institutional responsibilities and unresolved interpretations |
| 04 — Gap Analysis | Confirmed current-state baseline and agreed target outcomes |
| 05 — Product Requirements Document | Validated needs, process rules, constraints and priorities |
| 06 — Technical Design | Approved functional and non-functional requirements |
| 07 — Implementation and Validation Plan | Prioritised scope, dependencies, risks and acceptance criteria |

The exact numbering and titles may be adjusted when the complete project documentation register is established. Any changes should be applied consistently across the repository.

---

# 12. Conclusion

Publicly available evidence establishes that SERVE, I.P. provides business registration services and introduced RegiNet in December 2024 as a digital business registration database. A subsequent PROSIVU account describes improvements in centralised access to business information and branch-office operations.

These developments provide the starting point for an evidence-based assessment, not a justification for assuming that the current platform must be replaced.

The next priority is to validate the actual business processes, legal rules, system capabilities, stakeholder responsibilities and operational constraints through authorised discovery.

Only after that work should the project define target-state workflows, identify verified gaps, establish product requirements and select an appropriate technical solution.

**Recommended next deliverable:** Document 02 — Business Process Assessment and Modelling, beginning with the current-state process inventory and then developing proposed TO-BE workflows subject to institutional and legal validation.

---

## References

1. SERVE, I.P. — Official website: https://serve.gov.tl/
2. SERVE, I.P. — “SERVE,I.P. launch Reginet system,” published 18 December 2024: https://serve.gov.tl/2024/12/18/servei-p-launch-reginet-system/
3. PROSIVU — “RegiNet: A Turning Point for Timor-Leste's Business Registration System,” published 20 June 2025: https://www.prosivu.tl/featured-stories/reginet-a-turning-point-for-timor-lestes-business-registration-system/

**Document status:** Version 0.1 — preliminary assessment based on public sources. Not an official institutional finding, legal opinion or authorisation to access or modify existing systems.
