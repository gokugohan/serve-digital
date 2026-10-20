# SD-DOC-04 — GAP ANALYSIS

**Project:** SERVE Digital — Independent Modernisation Proposal  
**Institution:** Serviço de Registo e Verificação Empresarial, I.P. (SERVE, I.P.), Timor-Leste  
**Document ID:** SD-DOC-04  
**Version:** 0.1 — Preliminary Assessment  
**Status:** Draft for Validation  
**Language:** English  
**Prepared for:** Independent technical and business analysis  
**Classification:** Working Document — Not an Official SERVE Assessment

---

## 1. Executive Summary

This document identifies and prioritises the gaps that must be investigated when assessing potential improvements to business registration, verification, case management, records management, and related services administered by SERVE, I.P.

The analysis builds on:

- SD-DOC-01 — AS-IS Current State Assessment.
- SD-DOC-02 — Business Process Assessment and Modelling.
- SD-DOC-03 — Institutional and Legal Requirements Register.

Publicly available information indicates that SERVE introduced the RegiNet system in December 2024. Public reporting also describes an earlier environment involving spreadsheets and databases, followed by centralisation of business registration records. However, the available information does not establish RegiNet's current technical architecture, functional coverage, operational performance, security controls, data quality, or integration capabilities.

Consequently, this document does not classify any specific RegiNet capability as deficient without evidence.

Instead, it establishes a structured gap-analysis framework covering:

1. Business processes and service delivery.
2. Legal and institutional compliance.
3. Data quality and business identity.
4. Workflow, review, and decision-making.
5. Certificates and official documents.
6. Search and business verification.
7. Reporting and management information.
8. Security, access control, and auditability.
9. Integration and data migration.
10. Operational resilience and support.
11. Governance, usability, and accessibility.

The principal objective is to determine what must be validated, what outcomes should be achieved, and which modernisation approach would be appropriate.

Three strategic options must remain open:

- **Option A:** Improve the existing RegiNet platform.
- **Option B:** Extend RegiNet or integrate it with complementary services.
- **Option C:** Replace selected components or the entire platform through an authorised, controlled transition.

The preferred option must be selected only after an evidence-based assessment involving the appropriate SERVE stakeholders.

## 2. Purpose

The purpose of this document is to:

- Compare the publicly understood current environment with the proposed target operating capabilities.
- Identify confirmed, potential, and unknown gaps.
- Establish a preliminary gap register.
- Assess business, legal, technical, security, and operational implications.
- Prioritise areas requiring investigation.
- Define validation activities, responsibilities, and evidence requirements.
- Establish decision criteria for selecting a modernisation approach.
- Provide inputs to the Product Requirements Document, technical design, implementation roadmap, and risk register.

This document is an independent planning artefact. It is not a formal audit, an official evaluation of RegiNet, or a statement of SERVE's internal operational performance.

## 3. Scope

### 3.1 In scope

The assessment covers capabilities relevant to the following service areas:

- New business registration.
- Application submission and completeness checks.
- Duplicate detection and business-record verification.
- Application review and authorised decisions.
- Registration completion and certificate issuance.
- Amendments to existing business records.
- Business information search and verification.
- Management reporting and operational oversight.
- Access control, audit trails, and information security.
- Data exchange, migration, backup, and recovery.
- User experience and service accessibility.

### 3.2 Out of scope

The following activities are excluded from the current independent assessment:

- Penetration testing or security testing of RegiNet.
- Access to restricted SERVE systems or confidential records.
- Extraction or copying of RegiNet data without authorisation.
- Modification of SERVE's production systems.
- Definitive legal interpretation without qualified legal review.
- Approval of official business-registration decisions.
- Migration of operational records.
- Replacement or decommissioning of RegiNet.
- Claims about internal service performance without reliable evidence.

These activities may be considered in a future phase if formally authorised.

## 4. Assessment Methodology

### 4.1 Evidence classification

Every gap must be assigned an evidence status.

| Status | Meaning | Permitted conclusion |
|---|---|---|
| Confirmed gap | Reliable evidence demonstrates that a required capability is absent, deficient, or not compliant. | A corrective action may be proposed, subject to approval. |
| Potential gap | A plausible weakness exists but has not been verified. | Further investigation is required. |
| Unknown | Evidence is insufficient to determine whether the capability exists or performs adequately. | No deficiency may be asserted. |
| No gap identified | Available evidence demonstrates that the target requirement is satisfied within the assessed scope. | No immediate corrective action is indicated; residual risks may remain. |
| Not applicable | The requirement has been confirmed as outside the applicable service or legal scope. | Document the justification and approving authority. |

**Important:** Lack of publicly available information is not evidence that a capability is missing.

### 4.2 Assessment dimensions

Each gap will be evaluated against six dimensions:

1. **Business impact:** Effect on applicants, staff, and service delivery.
2. **Legal and institutional impact:** Potential effect on statutory duties and authorised decisions.
3. **Security and privacy impact:** Potential effect on confidentiality, integrity, and availability.
4. **Operational impact:** Effect on processing, continuity, and staff workload.
5. **Technical impact:** Effect on maintainability, interoperability, and reliability.
6. **Evidence confidence:** Strength and completeness of the information supporting the finding.

### 4.3 Priority classification

| Priority | Definition | Expected response |
|---|---|---|
| P1 — Critical | A verified issue creates a serious legal, security, integrity, or service-continuity risk. | Immediate escalation and controlled remediation planning. |
| P2 — High | A material deficiency significantly affects service delivery, accountability, or operational control. | Prioritised investigation and remediation. |
| P3 — Medium | A deficiency affects efficiency, usability, reporting, or maintainability without an established critical risk. | Planned improvement. |
| P4 — Low | A minor enhancement or optimisation opportunity. | Consider in a later release. |
| Unrated | Insufficient evidence to assign a defensible priority. | Validate before committing to remediation. |

A preliminary investigation priority is not the same as a confirmed severity rating. An unknown capability may deserve early investigation without being classified as an existing critical deficiency.

## 5. Current-State Baseline

The following baseline separates public information from matters that remain unverified.

### 5.1 Publicly documented information

The initial assessment identifies the following:

- SERVE publishes information and forms relating to business registration and associated services.
- SERVE announced the introduction of RegiNet in December 2024.
- Public reporting describes RegiNet as a business-registration database and reports that it centralised records previously managed through tools including Excel and Access.
- Publicly visible service materials cover activities such as new registration, renewal, changes to existing records, additional business activities, certificates, and related documentation.

These observations provide context but do not establish the completeness, performance, or quality of the current operational system.

### 5.2 Information requiring validation

The following remain unknown unless verified through authorised assessment:

- The full set of RegiNet features and supported workflows.
- The current system architecture and hosting model.
- The completeness and accuracy of business records.
- Whether all relevant branches and staff use the same workflows.
- The implementation of role-based permissions and separation of duties.
- The completeness and immutability of audit records.
- The legal and technical controls governing official documents.
- The availability of APIs and other integration mechanisms.
- The existence and quality of backup and disaster-recovery arrangements.
- The availability of service-level metrics and operational dashboards.
- The maintainability, support arrangements, and lifecycle costs of the system.

## 6. Gap Register

The register below is preliminary. Status and priority reflect the evidence currently available, not a verified inspection of RegiNet.

### 6.1 Business processes and service delivery

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-001 | Process standardisation | Public information identifies several service types; internal procedures are not verified. | Documented, approved workflows with clear responsibilities and exception handling. | Unknown | P2 |
| GAP-002 | Application completeness | Public service forms are available; internal validation rules are unknown. | Consistent, documented completeness checks and correction procedures. | Unknown | P2 |
| GAP-003 | Case tracking | RegiNet exists, but the coverage of case tracking and status management is unverified. | Traceable application status, ownership, timestamps, and next actions. | Unknown | P2 |
| GAP-004 | Processing-time monitoring | No verified baseline of internal processing times is available. | Reliable measurement of elapsed time, queues, delays, and completed cases. | Unknown | P3 |
| GAP-005 | Exception handling | Internal procedures for incomplete, disputed, or unusual applications are unknown. | Documented exception paths with authorised resolution. | Unknown | P2 |

### 6.2 Legal and institutional compliance

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-006 | Legal traceability | Relevant legal instruments have been identified preliminarily; operational rule mapping is incomplete. | Approved mapping between applicable legal provisions, business rules, and system behaviour. | Potential gap | P2 |
| GAP-007 | Decision authority | Internal delegation arrangements and system enforcement are unverified. | Decisions restricted to authorised roles under approved delegation rules. | Unknown | P1 validation priority |
| GAP-008 | Registration and licensing distinction | The legal framework treats business registration and economic activity licensing as related but distinct matters. | Clear process boundaries, responsibilities, and authorised hand-offs. | Potential gap | P2 |
| GAP-009 | Regulatory change management | Internal arrangements for updating rules after legal changes are unknown. | Controlled review, approval, testing, and deployment of rule changes. | Unknown | P3 |
| GAP-010 | Records retention and disclosure | Applicable operational schedules and disclosure rules require further validation. | Approved retention, access, disclosure, archival, and disposal rules. | Unknown | P2 |

### 6.3 Data quality and business identity

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-011 | Data completeness | No authorised data-quality assessment is available. | Measured completeness of mandatory fields and supporting records. | Unknown | P2 |
| GAP-012 | Duplicate detection | The existence and effectiveness of current duplicate-detection controls are unverified. | Consistent duplicate-search rules and controlled resolution. | Unknown | P2 |
| GAP-013 | Data validation | Current field-level and cross-field validation rules are unknown. | Documented validation rules with clear handling of invalid or conflicting information. | Unknown | P2 |
| GAP-014 | Change history | The extent of historical record versioning is unknown. | Traceable changes to important business attributes, including actor, time, and reason. | Unknown | P2 |
| GAP-015 | Data ownership | Authoritative sources and responsibility for maintaining each data element are not fully mapped. | Defined data owners, authoritative sources, and correction procedures. | Potential gap | P2 |

### 6.4 Workflow, review, and decisions

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-016 | Review workflow | Internal review stages and system support are unverified. | Approved workflow with explicit review and decision stages. | Unknown | P2 |
| GAP-017 | Separation of duties | Current role permissions and approval controls are unknown. | Appropriate segregation of application processing, review, approval, and administration. | Unknown | P1 validation priority |
| GAP-018 | Decision rationale | The recording of reasons for approval, rejection, or return is unverified. | Recorded, attributable decisions with required rationale. | Unknown | P2 |
| GAP-019 | Escalation and overdue cases | Escalation rules and notification mechanisms are unknown. | Approved escalation rules and monitoring of overdue work. | Unknown | P3 |
| GAP-020 | Delegated authority | Current handling of absence, delegation, and reassignment is unknown. | Controlled reassignment and delegation within legally authorised boundaries. | Unknown | P2 |

### 6.5 Certificates and official documents

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-021 | Document generation | Published certificate-related materials exist; the internal generation process is unverified. | Controlled generation of approved document types from authoritative records. | Unknown | P2 |
| GAP-022 | Document integrity | Current verification mechanisms are unknown. | Appropriate controls to detect unauthorised document alteration or forgery. | Unknown | P2 |
| GAP-023 | Document versioning | Current template and document-version controls are unverified. | Approved templates, version control, and traceable issuance. | Unknown | P3 |
| GAP-024 | Reissue and correction | Rules and controls for corrected or reissued certificates are unknown. | Traceable correction and reissue procedures that preserve the original history. | Unknown | P2 |

### 6.6 Search, verification, and public services

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-025 | Business search | Public registration information is available; search coverage and functionality require verification. | Reliable search using approved identifiers and business attributes. | Unknown | P2 |
| GAP-026 | Public information controls | The precise public/private information boundary is not established. | Approved disclosure rules, with restricted information protected. | Unknown | P1 validation priority |
| GAP-027 | Verification of records | The availability and reliability of formal verification mechanisms are unknown. | A controlled method for verifying the authenticity and current status of permitted records or documents. | Unknown | P2 |
| GAP-028 | Accessibility and connectivity | Actual user access conditions and accessibility performance have not been measured. | Usable services suitable for the intended users, devices, languages, and connectivity conditions. | Unknown | P3 |

### 6.7 Reporting and operational oversight

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-029 | Management reporting | Public statistics exist, but the internal reporting model and data definitions are unknown. | Reliable, documented operational and management reports. | Unknown | P3 |
| GAP-030 | Performance indicators | No verified operational baseline is available. | Defined indicators for volume, processing time, backlog, correction rates, and quality. | Unknown | P3 |
| GAP-031 | Audit and compliance reporting | Internal reporting and evidence-collection capabilities are unverified. | Controlled reporting that supports authorised audit and oversight activities. | Unknown | P2 |

### 6.8 Security, access, and auditability

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-032 | Identity and authentication | Current authentication mechanisms and assurance levels are unknown. | Approved authentication controls appropriate to user roles and risk. | Unknown | P1 validation priority |
| GAP-033 | Authorisation | Current permissions and enforcement are unverified. | Least-privilege access and server-side enforcement of role permissions. | Unknown | P1 validation priority |
| GAP-034 | Audit logging | The scope, protection, and retention of audit logs are unknown. | Protected, attributable records of security-sensitive and business-critical actions. | Unknown | P1 validation priority |
| GAP-035 | Security monitoring | Monitoring and incident-response arrangements are unknown. | Defined monitoring, escalation, incident handling, and evidence preservation. | Unknown | P1 validation priority |
| GAP-036 | Backup and recovery | Backup frequency, restoration testing, and recovery objectives are unknown. | Approved backup, recovery, and continuity arrangements supported by tests. | Unknown | P1 validation priority |

### 6.9 Integration, migration, and architecture

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-037 | Integration capabilities | API availability and existing integrations are unverified. | Documented, secure interfaces where integration is authorised and justified. | Unknown | P3 |
| GAP-038 | Data export and portability | Export formats, completeness, and contractual or legal constraints are unknown. | Authorised, documented data-export procedures with integrity controls. | Unknown | P2 |
| GAP-039 | Migration readiness | Data structure, quality, and migration feasibility have not been assessed. | Evidence-based migration plan with reconciliation, testing, and rollback controls if migration is approved. | Unknown | P3 |
| GAP-040 | Technical maintainability | Internal architecture, documentation, support arrangements, and dependencies are unknown. | Maintainable, documented architecture with sustainable support arrangements. | Unknown | P3 |

### 6.10 Governance, usability, and operations

| ID | Area | Current-state evidence | Target state | Status | Investigation priority |
|---|---|---|---|---|---|
| GAP-041 | Product and system ownership | Internal product governance and change approval arrangements are unverified. | Named accountable owners and a controlled change process. | Unknown | P2 |
| GAP-042 | Staff training and support | Training, onboarding, and support arrangements are unknown. | Role-based training and documented support procedures. | Unknown | P3 |
| GAP-043 | User feedback | Internal and external feedback mechanisms have not been assessed. | A controlled mechanism for collecting, reviewing, and acting on feedback. | Unknown | P4 |
| GAP-044 | Service continuity | Availability targets, incident procedures, and recovery arrangements are unverified. | Documented service-continuity objectives and tested recovery procedures. | Unknown | P2 |

## 7. Consolidated Gap Analysis

The register identifies a substantial number of areas requiring validation. It does **not** establish that 44 deficiencies exist in RegiNet.

The current evidence supports three principal conclusions.

### 7.1 The first gap is an evidence gap

The independent proposal does not yet have sufficient authorised information to establish a definitive comparison between RegiNet's existing capabilities and the proposed target state.

The immediate objective should therefore be to establish a reliable baseline through stakeholder interviews, approved documentation, demonstrations, and controlled technical assessment.

### 7.2 High-risk controls require early verification

Even when their current implementation is unknown, several areas warrant early investigation because of their potential consequences:

- Authority to approve or reject applications.
- Separation of duties.
- Access to sensitive business information.
- Auditability of official decisions and record changes.
- Integrity of certificates and official documents.
- Backup, recovery, and incident response.

These are investigation priorities, not claims that current controls are absent.

### 7.3 Functional improvement must be evidence-led

The existence of a modern web interface or a new technology stack does not automatically establish better service delivery.

Any proposed improvement should demonstrate measurable benefits, such as reduced processing delays, improved data quality, stronger decision traceability, more reliable verification, or lower operational costs.

## 8. Root-Cause Analysis Framework

Once a potential or confirmed gap has been validated, the assessment should identify its underlying cause.

Possible cause categories include:

- **Legal:** The requirement or delegated authority is unclear or has changed.
- **Process:** The workflow is inconsistent, unnecessarily complex, or insufficiently documented.
- **People:** Responsibilities, training, or capacity are inadequate.
- **Data:** Information is incomplete, inconsistent, duplicated, or poorly governed.
- **Technology:** Existing functionality does not adequately support an approved requirement.
- **Integration:** Relevant systems cannot exchange information through an authorised and reliable mechanism.
- **Governance:** Ownership, approval, or change-control arrangements are unclear.
- **Infrastructure:** Hosting, connectivity, availability, or recovery arrangements do not meet approved objectives.
- **Measurement:** Required performance or compliance evidence is not collected or reported.

The team should not prescribe a software solution before identifying the root cause. For example, an unclear approval procedure may require an institutional decision rather than a new application feature.

## 9. Modernisation Options Analysis

The gap register does not predetermine the choice of platform.

### Option A — Improve RegiNet

Under this option, SERVE retains RegiNet and addresses verified deficiencies through configuration, workflow improvements, additional modules, security enhancements, or operational changes.

**Potential advantages**

- Avoids unnecessary replacement.
- May reduce migration complexity and operational disruption.
- May preserve existing investments and institutional familiarity.
- Could deliver improvements incrementally.

**Questions to validate**

- Can the existing platform support the required changes?
- Are source code, configuration, vendor support, and documentation available under authorised arrangements?
- Can security and maintainability requirements be met?
- Are the total costs and lifecycle risks acceptable?

### Option B — Extend or integrate with RegiNet

Under this option, RegiNet remains the core registration system while complementary services address specific needs.

Possible complementary services could include:

- Public verification interfaces.
- Management reporting.
- Document-authenticity verification.
- Applicant notifications.
- Internal dashboards.
- Approved data-exchange services.

**Potential advantages**

- Enables targeted improvements without replacing the entire platform.
- May reduce disruption to established operational processes.
- Allows capabilities to be delivered in manageable stages.

**Questions to validate**

- Are supported APIs or other approved interfaces available?
- Can integration be implemented securely and reliably?
- Which system remains authoritative for each data element?
- Can data consistency and auditability be maintained?
- Are interface ownership and support responsibilities clear?

### Option C — Replace selected components or the entire platform

Under this option, an alternative platform is introduced only where a justified business case and authorised decision support the change.

**Potential advantages**

- May address verified architectural or functional constraints.
- May provide greater control over selected workflows and integrations.
- May allow a modernised user experience and improved maintainability.

**Potential disadvantages**

- Migration can introduce data-integrity and continuity risks.
- Existing functions and undocumented business rules may be overlooked.
- Staff retraining and parallel operations may be required.
- Costs may be substantially higher than incremental improvements.
- Legal and operational approval may be more complex.

Replacement must not be recommended solely because an independent developer prefers a different technology stack.

## 10. Decision Criteria

The three options should be compared after sufficient evidence has been collected.

Use a scoring scale of 1–5, where 1 is poor and 5 is excellent. Each score must be supported by documented evidence. Unknowns should be marked **TBD**, not assigned an assumed score.

| Criterion | Suggested weight | Evidence required |
|---|---:|---|
| Legal and institutional compliance | 15% | Legal review, process mapping, and authorised requirements. |
| Functional fit | 15% | Demonstrations, requirements traceability, and gap validation. |
| Security and auditability | 15% | Approved security assessment and control evidence. |
| Data integrity and migration risk | 15% | Data profiling, export assessment, and reconciliation tests. |
| Integration and interoperability | 10% | Interface documentation and authorised integration tests. |
| Total lifecycle cost | 10% | Implementation, licensing, support, infrastructure, and transition estimates. |
| Operational continuity | 10% | Transition plan, recovery arrangements, and service-impact assessment. |
| Maintainability and supportability | 10% | Architecture review, support commitments, skills, and documentation. |
| **Total** | **100%** | |

The weighted score may support the decision, but it must not override mandatory legal requirements, unacceptable security risks, or operational constraints.

The final recommendation should document:

1. The selected option.
2. The evidence supporting the selection.
3. The options rejected and why.
4. The assumptions and remaining uncertainties.
5. The estimated costs, risks, and dependencies.
6. The required approvals and decision-makers.

## 11. Validation Plan

### Phase 1 — Institutional discovery

**Objective:** Understand the actual service model and governance arrangements.

Activities:

- Identify authorised stakeholders from registration operations, management, legal services, IT, information security, and records management.
- Validate the service inventory.
- Confirm business-process owners.
- Obtain approved procedures and relevant legal interpretations.
- Identify applicable approval and delegation rules.

**Outputs:** Validated stakeholder map, process inventory, and legal questions register.

### Phase 2 — Process validation

**Objective:** Establish how each in-scope service operates in practice.

Activities:

- Conduct structured interviews and workshops.
- Review approved process documentation.
- Walk through representative cases using authorised demonstrations or synthetic scenarios.
- Identify hand-offs, exceptions, duplicate work, and decision points.
- Compare documented procedures with observed practice.

**Outputs:** Validated AS-IS process models, exception inventory, and confirmed process gaps.

### Phase 3 — Technical and security assessment

**Objective:** Establish the capabilities and constraints of the existing platform.

Activities, subject to authorisation:

- Review architecture and deployment documentation.
- Assess authentication, authorisation, audit, and security monitoring.
- Review backup and recovery arrangements.
- Identify supported interfaces and integration dependencies.
- Assess application maintainability and support arrangements.
- Review operational metrics and incident history where access is permitted.

**Outputs:** Technical baseline, security findings, integration assessment, and operational risk register.

### Phase 4 — Data and records assessment

**Objective:** Determine whether information quality and governance support reliable services.

Activities, subject to authorisation:

- Review the data model and data dictionary.
- Assess mandatory-field completeness and consistency.
- Evaluate duplicate-detection methods.
- Examine record history and change traceability.
- Review retention, disclosure, and correction procedures.
- Assess export and migration feasibility if required.

Where actual personal or commercially sensitive data is not needed, use synthetic or appropriately anonymised samples.

**Outputs:** Data-quality assessment, records-governance findings, and migration feasibility report where applicable.

### Phase 5 — Prioritisation and recommendation

**Objective:** Convert validated findings into an approved improvement strategy.

Activities:

- Confirm each gap's status and evidence.
- Assess root causes and business impacts.
- Assign final severity and remediation priority.
- Compare the three modernisation options.
- Estimate costs, benefits, dependencies, and risks.
- Present findings to authorised decision-makers.

**Outputs:** Validated gap register, prioritised improvement backlog, and modernisation recommendation.

## 12. Validation Responsibilities

The following responsibilities are proposed and must be confirmed by SERVE.

| Stakeholder | Proposed responsibility |
|---|---|
| SERVE management | Confirm scope, priorities, governance, and institutional decisions. |
| Registration operations | Validate business processes, exceptions, and operational needs. |
| Legal advisers | Validate applicable legal obligations and decision authority. |
| IT and system owner | Provide authorised technical documentation and platform information. |
| Information security personnel | Assess security controls and operational risks. |
| Records or data-governance personnel | Validate data ownership, retention, quality, and disclosure requirements. |
| Finance or procurement | Validate cost assumptions and procurement constraints where applicable. |
| Independent proposer | Maintain the analysis, document evidence, identify options, and develop recommendations without representing the proposal as an authorised SERVE initiative. |

No stakeholder is assumed to have approved this document.

## 13. Relationship to Subsequent Documents

The gap register will provide inputs to the following deliverables.

| Document | Relationship |
|---|---|
| SD-DOC-05 — Product Requirements Document | Converts validated business needs and approved gaps into testable product requirements. |
| SD-DOC-06 — Technical Design | Defines a solution only after requirements and constraints are sufficiently established. |
| SD-DOC-07 — Implementation Roadmap | Sequences approved improvements and dependencies. |
| Security and Risk Assessment | Converts validated security and operational findings into treatment plans. |
| Data Migration Strategy | Defines migration only if an authorised decision requires it. |
| Testing and Acceptance Plan | Defines evidence required to demonstrate that approved requirements have been satisfied. |

The PRD may initially contain assumptions and open questions, but unvalidated gaps must not be presented as confirmed requirements or mandatory features.

## 14. Acceptance Criteria for This Analysis

This document will be considered validated when:

- The relevant stakeholders and service scope have been confirmed.
- Each material finding has supporting evidence or is explicitly marked unknown.
- Business processes have been validated by the responsible operational personnel.
- Legal requirements have been reviewed by appropriately qualified advisers.
- High-priority security and governance questions have been assigned to accountable owners.
- Each confirmed gap has a documented impact, root cause or investigation plan, and proposed treatment.
- The modernisation options have been assessed using comparable criteria.
- Remaining uncertainties, assumptions, and dependencies are documented.
- An authorised decision-maker has reviewed the resulting recommendations where required.

Until these criteria are met, the document remains a preliminary assessment.

## 15. Risks and Limitations

The principal limitations are:

- Public sources do not provide a complete view of RegiNet's internal capabilities.
- Existing operational procedures have not been independently verified.
- No production-system access or data profiling has been performed.
- Applicable legal provisions and their current implementation require formal validation.
- Costs and benefits cannot be estimated reliably until the scope and baseline are established.
- A replacement proposal may introduce risks that are avoidable through targeted improvements.

The analysis must be updated whenever reliable new evidence becomes available.

## 16. References

1. SERVE, I.P. — Official website: https://serve.gov.tl/
2. SERVE, I.P. — RegiNet launch announcement, 18 December 2024: https://serve.gov.tl/2024/12/18/servei-p-launch-reginet-system/
3. PROSIVU — RegiNet: A Turning Point for Timor-Leste's Business Registration System: https://www.prosivu.tl/featured-stories/reginet-a-turning-point-for-timor-lestes-business-registration-system/
4. SERVE, I.P. — Legislation: https://serve.gov.tl/legislations/
5. Jornal da República — Decree-Law No. 35/2012: https://www.mj.gov.tl/jornal/?q=node/1122
6. Timor-Leste Trade Information Portal — Decree-Law No. 16/2017: https://www.tip.mci.gov.tl/pt-pt/site/display/1152
7. Government of Timor-Leste — Information concerning Decree-Law No. 83/2022: https://timor-leste.gov.tl/?lang=en&p=32684
8. Jornal da República — Decree-laws: https://www.mj.gov.tl/jornal/?q=node/13

References provide context for preliminary analysis. They do not substitute for authorised internal evidence, a current legal review, or a formal technical assessment.

## 17. Conclusion

The preliminary gap analysis establishes a structured basis for evaluating potential improvements to SERVE's business-registration and verification services.

It does not establish that RegiNet requires replacement. The first priority is to validate the current state, confirm legal and operational requirements, and establish measurable service outcomes.

The recommended sequence is:

1. Validate the institutional and legal baseline.
2. Confirm business processes and accountable owners.
3. Assess existing technical, security, data, and operational capabilities through authorised means.
4. Confirm and prioritise actual gaps.
5. Compare improvement, extension, and replacement options.
6. Define the approved product requirements and implementation strategy.

**Recommended next deliverable:** SD-DOC-05 — Product Requirements Document (PRD), initially structured around validated business needs, provisional requirements, acceptance criteria, and an explicit register of unresolved questions.

The PRD should not assume that a new platform is authorised to replace RegiNet. It should define the proposed solution's intended outcomes and preserve the option to improve or integrate with existing systems if that proves to be the most appropriate approach.
