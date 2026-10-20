# SERVE DIGITAL
## 03 — Institutional and Legal Requirements Register

**Project:** SERVE Digital — Business Registration and Verification Platform  
**Institution:** Serviço de Registo e Verificação Empresarial, Instituto Público (SERVE, I.P.)  
**Document ID:** SD-DOC-03  
**Version:** 0.1 — Initial Draft  
**Status:** Preliminary Register — Pending Legal and Institutional Validation  
**Date:** 20 October 2026  
**Classification:** Project Working Document — Not an Official SERVE Document

---

# 1. Executive Summary

This document establishes a preliminary register of the institutional, legal, regulatory and operational requirements relevant to the proposed SERVE Digital platform.

Its purpose is to ensure that the product design, business workflows, data model, access controls and technical architecture are derived from the applicable legal framework and authorised institutional responsibilities.

The register identifies potentially relevant legal instruments, translates their subject matter into requirements requiring assessment, and records the evidence needed to validate each requirement.

The initial review identifies the following principal legal instruments:

- Decree-Law No. 35/2012, establishing SERVE and the new business registration system.
- Decree-Law No. 16/2017, establishing the commercial registration regime.
- Law No. 10/2017, concerning commercial companies.
- Decree-Law No. 34/2017, concerning licensing of economic activities.
- Decree-Law No. 83/2022, amending the economic activity licensing framework.
- Ministerial Diploma No. 33/2023, concerning prior declaration for commencing economic activities.
- Relevant ministerial diplomas governing SERVE's organisational arrangements, registration requirements, certificate templates and fees.

The existence and subject matter of these instruments are supported by official or government-published sources. However, their complete current legal effect, subsequent amendments, applicable transitional provisions and interaction must be verified before the platform's legal business rules are approved.

**This document is a requirements register, not a legal opinion.** A legal reviewer authorised by SERVE should confirm the interpretation and applicability of each instrument.

## 1.1 Objectives

The objectives are to:

1. Identify the legal framework relevant to SERVE Digital.
2. Define the institutional boundaries within which the platform may operate.
3. Establish traceable requirements for registration, verification, records and official outputs.
4. Identify obligations concerning decision authority, auditability, information disclosure and data retention.
5. Distinguish legal obligations from proposed operational controls.
6. Identify unresolved legal questions that could affect product scope or architecture.
7. Provide a foundation for the Gap Analysis and Product Requirements Document.

## 1.2 Guiding Principles

- No software feature may create a legal power that SERVE does not possess.
- Registration, licensing, notification and other administrative procedures must remain legally distinct.
- Automated validation must not be confused with an authorised administrative decision.
- Each legal requirement must be traceable to a source and a validated interpretation.
- Changes in legislation must be assessed before affected rules are changed in production.
- Personal and business information must be handled according to applicable law and authorised access rules.
- Unresolved legal questions must remain explicit rather than being converted into assumptions.

---

# 2. Scope

## 2.1 In Scope

This register covers requirements relating to:

- SERVE's institutional mandate and responsibilities.
- Business registration and commercial company information.
- Business types and legal classifications.
- Business name admissibility and registration identifiers.
- Registration applications, amendments and related procedures.
- Economic activity licensing and prior-declaration procedures.
- Decision authority and administrative accountability.
- Certificates and other official registration outputs.
- Business records, history and auditability.
- Access to and disclosure of registration information.
- Data retention, security and system governance.
- Fees and approved templates, where applicable.
- Interactions with other competent public authorities.

## 2.2 Out of Scope

This document does not:

- Replace formal legal advice.
- Determine the final interpretation of legislation.
- Establish new administrative powers.
- Define the final technical implementation.
- Approve the disclosure of confidential information.
- Authorise access to RegiNet or production data.
- Establish unverified retention periods, processing deadlines or service-level commitments.

---

# 3. Requirements Classification

Each register entry uses the following classifications.

| Classification | Meaning |
|---|---|
| Legal | A requirement derived from applicable legislation or another binding legal instrument |
| Institutional | A requirement derived from SERVE's authorised mandate, approved structure or formal procedures |
| Regulatory | A requirement established by a regulation, ministerial diploma or other applicable instrument |
| Operational | A control needed to implement an approved process consistently |
| Security | A control intended to protect systems, information and authorised operations |
| Technical | A system capability needed to satisfy an approved legal or business requirement |
| Unresolved | A question requiring authoritative clarification before implementation |

## 3.1 Validation Status

| Status | Meaning |
|---|---|
| Identified | A potentially relevant source or requirement has been identified |
| Preliminary | The requirement has been formulated but its applicability or interpretation is not fully confirmed |
| Pending Legal Review | Requires review by an authorised legal reviewer |
| Pending Institutional Confirmation | Requires confirmation by SERVE or the responsible authority |
| Validated | Evidence and interpretation have been accepted by the designated reviewer |
| Superseded | Replaced by a later requirement or legal instrument, with the relationship documented |

No requirement should be treated as fully validated solely because its source has been located online.

---

# 4. Preliminary Legal Source Register

The following instruments should be reviewed as a connected legal framework rather than in isolation.

| Source ID | Instrument | Subject | Preliminary relevance |
|---|---|---|---|
| LEG-001 | Decree-Law No. 35/2012 | Establishment of SERVE and the new business registration system | Institutional mandate, registration and verification responsibilities |
| LEG-002 | Decree-Law No. 16/2017 | Commercial registration | Registration procedures, registered entities and legal publicity |
| LEG-003 | Law No. 10/2017 | Commercial companies | Company types, corporate structure and legally relevant company information |
| LEG-004 | Decree-Law No. 34/2017 | Licensing of economic activities | Original framework for economic activity licensing |
| LEG-005 | Decree-Law No. 83/2022 | Amendment to the economic activity licensing framework | Revised licensing procedures and the relationship between prior declaration and other controls |
| LEG-006 | Ministerial Diploma No. 33/2023 | Prior declaration for commencing economic activities | Applicable declaration forms and procedures, subject to confirmation of its current legal effect |
| LEG-007 | Relevant SERVE ministerial diplomas, including Nos. 31, 32, 33 and 34/2018 as published by SERVE | Organisational regulation, certificate templates, registration requirements and fees | Operational procedures, templates and applicable charges |
| LEG-008 | Government Decree No. 28/2017 | Company act templates | Approved templates and company-document requirements, where applicable |
| LEG-009 | Applicable administrative procedure legislation | Administrative decisions and procedural safeguards | Decision recording, notification, correction and review, subject to applicability |
| LEG-010 | Other applicable legislation and regulations | Records, privacy, cybersecurity, electronic transactions and sectoral licensing | Additional legal constraints to identify during legal review |

## 4.1 Official and Government Sources

The following sources provide the starting point for the legal review:

1. **SERVE, I.P. — Legislation:**  
   https://serve.gov.tl/legislations/

2. **SERVE, I.P. — Portuguese legislation page:**  
   https://serve.gov.tl/pt/legislations/

3. **Jornal da República — Decree-Law No. 35/2012:**  
   https://www.mj.gov.tl/jornal/?q=node/1122

4. **Timor-Leste Trade Information Portal — Decree-Law No. 16/2017:**  
   https://www.tip.mci.gov.tl/pt-pt/site/display/1152

5. **Government of Timor-Leste — Informative note on the amendment to economic activity licensing:**  
   https://timor-leste.gov.tl/?lang=en&p=32684

6. **Jornal da República — Government decree-laws:**  
   https://www.mj.gov.tl/jornal/?q=node/13

The Trade Information Portal provides a description of Decree-Law No. 16/2017 as establishing the commercial registration regime. The Government's published note on Decree-Law No. 83/2022 describes changes to economic activity licensing, including the intended role of prior declaration and the relationship with sectoral licensing. These descriptions are useful for initial scoping but do not replace examination of the complete legal texts and subsequent amendments.

---

# 5. Institutional Requirements Register

## 5.1 Institutional Mandate

| ID | Requirement | Type | Priority | Validation status |
|---|---|---|---|---|
| IR-001 | The platform must support only functions within SERVE's legally established mandate and formally delegated responsibilities. | Legal / Institutional | Critical | Pending Legal Review |
| IR-002 | Each administrative action must be associated with an authorised institutional role. | Institutional / Security | Critical | Preliminary |
| IR-003 | The platform must distinguish business registration from economic activity licensing and other regulatory procedures. | Legal / Institutional | Critical | Pending Legal Review |
| IR-004 | Where a process requires action by another competent authority, the system must record the appropriate referral or authorised interface rather than assume SERVE can make that decision. | Legal / Operational | Critical | Pending Institutional Confirmation |
| IR-005 | The platform must support the registration and verification responsibilities confirmed by applicable law. | Legal / Functional | Critical | Pending Legal Review |
| IR-006 | Institutional responsibilities, decision powers and escalation paths must be configurable only within approved boundaries. | Institutional / Technical | High | Preliminary |
| IR-007 | The platform must preserve a record of the authority under which consequential administrative decisions are made. | Institutional / Audit | High | Pending Legal Review |

## 5.2 Institutional Governance

The platform should support the following governance arrangements once confirmed:

- A designated business owner.
- An authorised legal reviewer.
- A designated technical owner.
- Approved user-role definitions.
- A controlled process for changing legal or operational rules.
- Documented approval of business process changes.
- A process for reviewing audit findings and compliance exceptions.

These are proposed governance requirements. Their precise organisational allocation must be confirmed with SERVE.

---

# 6. Commercial Registration Requirements

## 6.1 Registration of Businesses

| ID | Requirement | Source reference | Priority | Status |
|---|---|---|---|---|
| CR-001 | The platform must support only entity types and registration categories permitted by applicable law. | LEG-002, LEG-003 | Critical | Pending Legal Review |
| CR-002 | Each registration must preserve the official registration identifier assigned under the applicable rules. | LEG-002 | Critical | Pending Legal Review |
| CR-003 | Required registration information must be defined by entity type and applicable procedure. | LEG-002, LEG-003, LEG-007 | Critical | Pending Legal Review |
| CR-004 | The system must preserve the distinction between internal application identifiers and official registration numbers. | Derived technical control | High | Proposed |
| CR-005 | The platform must support the applicable business-name admissibility process where required. | LEG-001, LEG-002 | High | Pending Legal Review |
| CR-006 | Registration completion must occur only after the required procedural and decision conditions have been met. | LEG-002 and applicable procedures | Critical | Pending Legal Review |
| CR-007 | The platform must retain the information necessary to identify the registered entity and its legally relevant attributes. | LEG-002, LEG-003 | Critical | Pending Legal Review |
| CR-008 | The system must support the applicable registration process for each legally recognised category, without assuming that all categories follow an identical workflow. | LEG-002, LEG-003 | High | Pending Legal Review |

### Implementation implications

The data model should separate the business entity, registration application, decision, supporting documents and issued documents.

The system should not generate an official registration number merely because an application is created. Number allocation must follow the confirmed legal and operational rules.

## 6.2 Amendments and Historical Records

| ID | Requirement | Source reference | Priority | Status |
|---|---|---|---|---|
| CR-009 | Changes to registered information must follow the applicable amendment procedure. | LEG-002, LEG-003 | Critical | Pending Legal Review |
| CR-010 | The platform must identify which attributes may be changed and which require additional evidence or approval. | LEG-002, LEG-003, LEG-007 | Critical | Pending Legal Review |
| CR-011 | The platform should preserve the history of authorised changes where required by applicable rules. | Legal review required; proposed control | High | Pending Legal Review |
| CR-012 | The system must distinguish the date a change becomes legally effective from the date it is entered into the system where the distinction applies. | Legal review required; proposed control | High | Pending Legal Review |
| CR-013 | Corrections to historical information must not silently overwrite records where historical traceability is required. | Proposed records-integrity control | High | Proposed |
| CR-014 | Duplicate records must be resolved only through an authorised procedure that preserves necessary identifiers and history. | Derived operational control | High | Proposed |

The exact retention and historical-record requirements must be determined from applicable law and approved records-management policies.

---

# 7. Economic Activity Licensing and Prior Declaration

This section is particularly important because the platform must not combine distinct legal procedures into a single generic approval workflow.

Decree-Law No. 34/2017 established a framework for licensing economic activities. Decree-Law No. 83/2022 amended that framework. The Government's published explanatory note describes the amendment as introducing a prior-declaration approach, while also discussing the relationship with sectoral licensing and transitional arrangements.

The legal effect of these provisions must be assessed together with the relevant implementing instruments, including Ministerial Diploma No. 33/2023 listed on SERVE's legislation page.

## 7.1 Requirements

| ID | Requirement | Source reference | Priority | Status |
|---|---|---|---|---|
| LIC-001 | Business registration and economic activity licensing must be modelled as distinct processes. | LEG-004, LEG-005 | Critical | Pending Legal Review |
| LIC-002 | The system must implement only the licensing or declaration procedures applicable to the activity and circumstances concerned. | LEG-004, LEG-005, LEG-006 | Critical | Pending Legal Review |
| LIC-003 | The platform must not impose an additional approval step unless supported by an applicable legal or authorised procedural requirement. | LEG-005 and applicable sectoral legislation | Critical | Pending Legal Review |
| LIC-004 | Where another authority is responsible for sectoral licensing, the platform must not treat SERVE as the decision-maker for that licensing matter without legal authority. | LEG-005 and sectoral legislation | Critical | Pending Institutional Confirmation |
| LIC-005 | Required declarations, forms and supporting information must follow the applicable approved instruments. | LEG-005, LEG-006 | High | Pending Legal Review |
| LIC-006 | The platform must distinguish registration status from any separately applicable licence, declaration or sectoral authorisation status. | Derived from LEG-002, LEG-004, LEG-005 | Critical | Proposed |
| LIC-007 | Any automated rules concerning activity eligibility, risk, restrictions or authorisation must be supported by current legal sources. | LEG-004, LEG-005 and sectoral legislation | Critical | Pending Legal Review |

## 7.2 Legal Questions to Resolve

Before implementing this module, SERVE's legal reviewer must establish:

1. Which procedures currently apply following the amendments to the economic activity licensing framework?
2. Which implementing instruments are currently in force?
3. What is the legal effect and scope of the prior-declaration process?
4. Which activities require separate sectoral licences or approvals?
5. Which activities and decisions fall within SERVE's responsibilities?
6. What information must be recorded when a declaration is submitted?
7. Which deadlines, acknowledgements or other procedural steps apply?
8. How should the platform represent a business that is registered but subject to a separate licensing requirement?

**No definitive answer should be encoded until these questions are resolved from the current legal texts and authorised institutional guidance.**

---

# 8. Decision-Making and Administrative Accountability

| ID | Requirement | Type | Priority | Status |
|---|---|---|---|---|
| DEC-001 | The platform must distinguish administrative checks, substantive review, recommendations and authorised decisions. | Institutional / Operational | Critical | Proposed |
| DEC-002 | Only users with the appropriate authority may make legally effective decisions through the platform. | Legal / Security | Critical | Pending Legal Review |
| DEC-003 | The system must record the identity of the decision-maker and the decision outcome. | Audit / Operational | Critical | Pending Legal Review |
| DEC-004 | Decision reasons and supporting references must be recorded where required by applicable law or procedure. | Legal / Operational | High | Pending Legal Review |
| DEC-005 | The system must enforce authorised decision-state transitions. | Technical / Operational | Critical | Proposed |
| DEC-006 | Changes to completed decisions must follow a controlled, authorised procedure. | Legal / Audit | High | Pending Legal Review |
| DEC-007 | Rejected, withdrawn, corrected or otherwise discontinued cases must be handled according to the applicable procedure. | Legal / Operational | High | Pending Legal Review |
| DEC-008 | System administrators must not automatically acquire business-decision authority through technical privileges. | Security / Institutional | High | Proposed |

The platform should support separation of duties where required by SERVE's approved control framework. The precise roles and restrictions must be confirmed before implementation.

---

# 9. Certificates and Official Documents

SERVE publishes certificate-related materials and relevant ministerial instruments on its official legislation page. The current templates, applicable fees and authorisation requirements must be verified from the authoritative instruments.

| ID | Requirement | Source reference | Priority | Status |
|---|---|---|---|---|
| DOC-001 | The platform must generate only document types SERVE is authorised to issue. | LEG-001, LEG-002, LEG-007 | Critical | Pending Legal Review |
| DOC-002 | Official document templates must follow the applicable approved versions. | LEG-007 | Critical | Pending Legal Review |
| DOC-003 | Certificate numbering or reference generation must follow the applicable rules. | LEG-007 and related instruments | High | Pending Legal Review |
| DOC-004 | Issued documents must be traceable to the relevant registration record and authorising event where applicable. | Derived control | High | Proposed |
| DOC-005 | Document correction, replacement, cancellation and revocation must follow approved procedures. | Applicable legal instruments to be confirmed | High | Pending Legal Review |
| DOC-006 | Documents and supporting evidence must be accessible only to authorised users. | Applicable law and policy to be confirmed | Critical | Pending Legal Review |
| DOC-007 | Public verification of a document must disclose only permitted information. | Applicable disclosure rules to be confirmed | High | Pending Legal Review |
| DOC-008 | Fees must be configured according to the currently applicable approved fee schedule, where fees apply. | LEG-007 and subsequent instruments | High | Pending Legal Review |

The system must not treat the ability to generate a PDF as authority to issue an official document. Legal authorisation and issuance conditions must be enforced separately.

---

# 10. Information Access, Disclosure and Records Management

The current legal sources identified in this initial register do not establish a complete set of rules for every data-protection, confidentiality, disclosure, retention and deletion scenario relevant to the proposed platform.

These matters require a dedicated legal and records-management review.

## 10.1 Preliminary Requirements

| ID | Requirement | Type | Priority | Status |
|---|---|---|---|---|
| DAT-001 | The system must collect only information justified by the applicable registration, verification or administrative purpose. | Legal / Security | High | Pending Legal Review |
| DAT-002 | Access to personal and commercially sensitive information must be restricted according to applicable law and authorised responsibilities. | Legal / Security | Critical | Pending Legal Review |
| DAT-003 | Publicly available registration information must be distinguished from restricted internal information. | Legal / Security | Critical | Pending Legal Review |
| DAT-004 | Disclosure rules must define which information can be provided to applicants, authorised representatives, public users and other authorities. | Legal / Institutional | Critical | Pending Legal Review |
| DAT-005 | Retention periods must follow applicable legal and approved records-management requirements. | Legal / Records Management | Critical | Pending Legal Review |
| DAT-006 | Archiving and disposal must follow authorised retention and disposal procedures. | Legal / Records Management | High | Pending Legal Review |
| DAT-007 | Access to sensitive records and relevant exports should be logged according to approved policy. | Security / Audit | High | Proposed |
| DAT-008 | Corrections and changes to business records must preserve the level of history required by applicable law and policy. | Legal / Records Management | High | Pending Legal Review |
| DAT-009 | Data exports and transfers must be subject to authorised purpose, access and security controls. | Security / Institutional | High | Proposed |

## 10.2 Questions Requiring Legal Confirmation

- Which fields are public and which are restricted?
- Which personal information may be disclosed through search or certificate verification?
- What retention periods apply to applications, supporting documents, decisions and certificates?
- Which records may be corrected, archived, restricted or disposed of?
- What legal requirements govern sharing information with other public authorities?
- What rules apply to cross-border hosting or processing, if contemplated?
- What rights and procedures apply to requests for access or correction of personal information?

The platform architecture must accommodate the answers to these questions rather than assume a particular legal outcome.

---

# 11. Security and System Governance Requirements

The following controls are proposed to support the legal and institutional requirements. Their final implementation should be proportionate to the information handled and aligned with applicable law and approved security policies.

| ID | Requirement | Priority | Status |
|---|---|---|---|
| SEC-001 | Each staff user must have an individually attributable account. | Critical | Proposed |
| SEC-002 | Access must be governed by approved roles and, where applicable, office or record scope. | Critical | Proposed |
| SEC-003 | Privileged access must be restricted and reviewed. | High | Proposed |
| SEC-004 | Authentication and session controls must be appropriate to the risk and approved policy. | High | Pending Security Review |
| SEC-005 | Sensitive information must be protected in transit and at rest using appropriate controls. | Critical | Pending Security Review |
| SEC-006 | Critical administrative actions and business decisions must generate protected audit evidence. | Critical | Proposed |
| SEC-007 | Backup, restoration and recovery procedures must be documented and tested. | High | Proposed |
| SEC-008 | Security incidents must be handled under an approved incident-response procedure. | High | Pending Institutional Confirmation |
| SEC-009 | Production configuration and legal-rule changes must be authorised and traceable. | Critical | Proposed |
| SEC-010 | Technical maintenance privileges must be separated from business approval authority. | High | Proposed |

These controls do not establish that the current RegiNet system lacks equivalent capabilities. They define matters to assess and requirements for the proposed platform if it proceeds.

---

# 12. Legal Change Management

The platform must be designed so that changes in applicable law can be assessed without uncontrolled alteration of business rules.

## 12.1 Proposed Change Process

1. Identify a new or amended legal instrument.
2. Record its publication details and effective-date provisions.
3. Obtain legal analysis of its applicability and impact.
4. Identify affected business processes and requirements.
5. Assess required changes to forms, validation rules, workflows, documents and reports.
6. Obtain the required institutional approvals.
7. Implement and test the authorised changes.
8. Deploy through the approved release process.
9. Retain the previous rule version and relevant change evidence.
10. Confirm that the new rules are applied from the correct effective date.

## 12.2 Configuration Requirements

Where appropriate, the system should support versioned configuration for:

- Required fields and documents.
- Application checklists.
- Business types and classifications.
- Approved templates.
- Fees and charges.
- Workflow conditions.
- Effective dates.
- Applicable decision roles.

Configuration must not be used to bypass legislation, alter legally binding decisions without authority or introduce unapproved procedures.

---

# 13. Requirements Traceability

Every validated legal requirement should be linked to the process and system behaviour that implements it.

The proposed traceability chain is:

**Legal Source → Legal Interpretation → Requirement ID → Business Process → PRD Requirement → Technical Component → Test Case → Evidence of Compliance**

Example:

| Stage | Illustrative reference |
|---|---|
| Legal source | Decree-Law No. 16/2017 |
| Interpretation | To be confirmed by legal review |
| Requirement | CR-002 — preserve the official registration identifier |
| Business process | BP-01 — New Business Registration |
| PRD requirement | The platform must preserve and validate the official registration identifier |
| Technical component | Registry module and database constraints |
| Test case | Confirm that an authorised registration cannot create an invalid or duplicate official identifier under the applicable rules |
| Evidence | Approved test result and audit record |

This example demonstrates traceability only. The legal interpretation and precise acceptance criteria must be validated before being treated as authoritative.

---

# 14. Priority and Validation Framework

## 14.1 Priority Definitions

| Priority | Meaning |
|---|---|
| Critical | Must be resolved before the affected functionality can be approved for production |
| High | Required before the affected process is accepted for operational use |
| Medium | Important for completeness or efficiency; may be phased according to approved scope |
| Low | Desirable improvement with limited immediate impact |

A high-priority designation does not itself establish a statutory obligation. The requirement's legal basis and validation status must remain separately recorded.

## 14.2 Required Reviewers

| Review function | Responsibility |
|---|---|
| Legal reviewer | Confirm legal sources, applicability, interpretation and effective dates |
| Business process owner | Confirm operational processes and responsibilities |
| Institutional management | Confirm mandate, authority and policy decisions |
| Technical reviewer | Confirm feasible implementation and security controls |
| Records or data-protection function, where designated | Confirm retention, access, disclosure and data-handling requirements |

---

# 15. Outstanding Legal and Institutional Questions

The following questions must be resolved before the relevant features can be approved for production.

| ID | Question | Impact if unresolved |
|---|---|---|
| Q-001 | What is the complete current legal framework governing SERVE's mandate and organisational responsibilities? | Overall product scope |
| Q-002 | Which amendments or implementing instruments affect the identified legal sources? | Business rules and compliance |
| Q-003 | Which business types and registration procedures are currently applicable? | Registry design and workflows |
| Q-004 | What is the current legal relationship between registration and economic activity licensing? | Service boundaries and workflow design |
| Q-005 | Which prior-declaration and sectoral licensing rules apply to each relevant activity? | Activity-related functionality |
| Q-006 | Which roles are authorised to approve, reject, amend or revoke particular records or documents? | Access control and decision workflows |
| Q-007 | What official identifiers, numbering rules and certificate templates must be used? | Data model and document generation |
| Q-008 | What information may be disclosed publicly or to other authorities? | Search, verification and reporting |
| Q-009 | What retention and disposal rules apply to applications, documents, decisions and audit records? | Records architecture |
| Q-010 | Which legal and contractual constraints apply to migration from RegiNet? | Migration feasibility and transition planning |
| Q-011 | Which accessibility, electronic-document or electronic-signature requirements apply, if any? | User journeys and document handling |
| Q-012 | Which cybersecurity, incident-reporting and hosting requirements apply to the proposed deployment? | Infrastructure and operational security |

---

# 16. Acceptance Criteria

This register is ready to support the Gap Analysis and PRD when:

- [ ] Relevant legal instruments have been identified and their current status checked.
- [ ] Applicable provisions have been reviewed by an authorised legal reviewer.
- [ ] Institutional responsibilities and decision authorities have been confirmed.
- [ ] Registration and licensing processes have been legally distinguished.
- [ ] Business types, forms and official outputs have been validated.
- [ ] Access, disclosure and records-management requirements have been identified.
- [ ] Security and audit controls have been assessed against approved policy.
- [ ] Each requirement has an identifier, priority, source and validation status.
- [ ] Unresolved legal questions have assigned owners and follow-up actions.
- [ ] Requirements are traceable to business processes and proposed system behaviour.
- [ ] The appropriate authority has accepted the register's status and limitations.

Where formal legal review is not available, the document must remain a preliminary research register and must not be represented as a complete or approved statement of the applicable law.

---

# 17. Conclusion

The proposed SERVE Digital platform must be designed around the legal and institutional responsibilities of SERVE, I.P., rather than around assumptions about what software should do.

The preliminary legal review identifies the principal instruments governing SERVE, commercial registration, commercial companies and economic activity licensing. It also identifies significant questions concerning decision authority, official documents, information disclosure, records retention and legal change management.

The next step is to validate the legal sources and requirements, resolve the highest-impact questions and then compare the verified current state with the approved target state.

This will provide the basis for **Document 04 — Gap Analysis**, followed by the Product Requirements Document and Technical Design.

**Document status:** Version 0.1 — Preliminary legal and institutional requirements register, pending authoritative legal and institutional validation.

---

## References

1. SERVE, I.P. — Legislation: https://serve.gov.tl/legislations/
2. Jornal da República — Decree-Law No. 35/2012: https://www.mj.gov.tl/jornal/?q=node/1122
3. Timor-Leste Trade Information Portal — Decree-Law No. 16/2017: https://www.tip.mci.gov.tl/pt-pt/site/display/1152
4. Government of Timor-Leste — Informative note on the economic activity licensing amendment: https://timor-leste.gov.tl/?lang=en&p=32684
5. Jornal da República — Government decree-laws: https://www.mj.gov.tl/jornal/?q=node/13

All sources must be checked for completeness, subsequent amendments, applicable effective dates and authoritative legal interpretation before production requirements are approved.
