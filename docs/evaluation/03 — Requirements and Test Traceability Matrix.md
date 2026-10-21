# SD-EVAL-03 — Requirements and Test Traceability Matrix

**Product:** SERVE Digital  
**Document ID:** SD-EVAL-03  
**Version:** 1.0  
**Status:** Evaluation Baseline  
**Audience:** Quality Assurance, Technical Evaluators, Project Auditors, System Architects  
**Target Platform:** SERVE Digital — Business Registration and Verification Platform  
**Delivery Baseline:** Milestone M7 / M8 Complete (155 automated tests passing)  
**Date:** 22 October 2026  

---

## 1. Traceability Summary

All 155 automated tests (88 Unit Tests + 67 Integration Tests) in the test suite validate specific statutory and functional requirements established in Documents SD-DOC-05, SD-DOC-06, and SD-DOC-07.

| Milestone | Functional Scope | Unit Tests | Integration Tests | Total Tests | Status |
|---|---|:---:|:---:|:---:|:---:|
| **M1** | Environment, Base Health & Database Migrations | — | 1 | 1 | **Passed** |
| **M2** | Identity, Authentication & Base Registry | 16 | 17 | 33 | **Passed** |
| **M3** | Case Management Lifecycle & Reviews | 24 | 13 | 37 | **Passed** |
| **M4** | Business Registry Enhancement & Material History | 12 | 9 | 21 | **Passed** |
| **M5** | Documents, Reporting, Notifications & Hangfire | 16 | 15 | 31 | **Passed** |
| **M6** | Amendments, Renewals, Activities & Representatives | 20 | 9 | 29 | **Passed** |
| **M7** | Security Hardening, Rate Limiting & Resilience | — | 3 | 3 | **Passed** |
| **Total** | **Full Solution Test Suite** | **88** | **67** | **155** | **100% Passed** |

---

## 2. Requirements to Code & Test Mapping Matrix

### 2.1 Identity & Access Control (Doc 05 §4 / Doc 06 §9)
| Requirement ID | Requirement Description | Implementation Components | Verification Tests |
|---|---|---|---|
| **REQ-AUTH-01** | Secure Cookie Authentication | `AuthController`, `Program.cs` (`AddCookie`, `serve.session`) | `AuthControllerTests.Login_WithValidCredentials_Returns200AndSetsCookie` |
| **REQ-AUTH-02** | Invalid Credential Rejection | `AuthController.LoginAsync` | `AuthControllerTests.Login_WithInvalidCredentials_Returns401` |
| **REQ-AUTH-03** | Account Lockout Protection | `DependencyInjection.cs` (`Lockout.MaxFailedAccessAttempts = 5`) | `SecurityHardeningTests.AccountLockout_TriggersAfterMaxFailedAttempts` |
| **REQ-AUTH-04** | Role-Based Authorization Policies | `Policies.cs`, `Program.cs` (`AddAuthorizationBuilder`) | `BusinessRecordsControllerTests.GetBusinessRecords_Unauthenticated_Returns401` |
| **REQ-AUTH-05** | Defensive Cookie Flags (HttpOnly, SameSite, Secure) | `Program.cs` (`CookieAuthenticationOptions`) | `SecurityHardeningTests.SessionCookie_HasDefensiveSecurityFlags` |

### 2.2 Business Registry & Entities (Doc 05 §5 / Doc 06 §6)
| Requirement ID | Requirement Description | Implementation Components | Verification Tests |
|---|---|---|---|
| **REQ-REG-01** | Immutable Material History Tracking | `BusinessRecordHistory`, `BusinessRecord.Update` | `BusinessRecordTests.Update_ChangesFieldsAndAppendsHistory`, `BusinessRecordsControllerTests.UpdateBusinessRecord_AsOfficer_Returns200AndAppendsHistory` |
| **REQ-REG-02** | Duplicate Legal Name Detection | `CheckDuplicateBusinessNameHandler` | `BusinessRecordsControllerTests.CheckDuplicate_WithExistingName_Returns200WithMatches` |
| **REQ-REG-03** | Lifecycle Transitions (Draft, Active, Suspended, Revoked) | `BusinessRecord.Activate`, `Suspend`, `Revoke` | `BusinessRecordTests.Activate_FromDraft_TransitionsToActive`, `BusinessRecordTests.Revoke_FromDraft_ThrowsInvalidOperationException` |
| **REQ-REG-04** | Economic Activities (CAE) Management | `BusinessActivity`, `AddBusinessActivityHandler` | `BusinessRecordTests.AddActivity_AddsSuccessfully`, `ActivitiesAndRepresentativesControllerTests.AddActivity_AsOfficer_Returns201` |
| **REQ-REG-05** | Legal Representatives Management | `BusinessRepresentative`, `AddBusinessRepresentativeHandler` | `BusinessRecordTests.AddRepresentative_AddsSuccessfully`, `ActivitiesAndRepresentativesControllerTests.AddRepresentative_AsOfficer_Returns201` |

### 2.3 Registration Case Management (Doc 05 §6 / Doc 06 §5)
| Requirement ID | Requirement Description | Implementation Components | Verification Tests |
|---|---|---|---|
| **REQ-CASE-01** | Finite State Machine Integrity (9 States) | `RegistrationCase`, `CaseStatus` | `RegistrationCaseTests.Submit_FromDraft_TransitionsToSubmitted`, `RegistrationCaseTests.Submit_WhenAlreadySubmitted_Throws` |
| **REQ-CASE-02** | Case Assignment to Registration Officers | `AssignCaseHandler`, `CaseAssignment` | `RegistrationCasesControllerTests.AssignCase_AsSupervisor_Returns200` |
| **REQ-CASE-03** | Structured Completeness Reviews | `ReviewCompletenessHandler`, `CompletenessReview` | `RegistrationCasesControllerTests.ReviewCompleteness_AsOfficer_Returns200` |
| **REQ-CASE-04** | Itemized Deficiency / Correction Requests | `RequestCorrectionHandler`, `CorrectionRequest`, `CorrectionItem` | `RegistrationCasesControllerTests.RequestCorrection_AsOfficer_Returns200AndTransitionsToCorrectionRequired` |
| **REQ-CASE-05** | Formal Decision Recording (Approve / Reject) | `RecordDecisionHandler`, `DecisionRecord` | `RegistrationCasesControllerTests.RecordDecision_Approve_Returns200AndCreatesBusinessRecord` |
| **REQ-CASE-06** | Amendments & Renewals Case Types | `CreateAmendmentCaseHandler`, `CreateRenewalCaseHandler` | `AmendmentAndRenewalCasesControllerTests.CreateAmendmentCase_AsApplicant_Returns201`, `AmendmentAndRenewalCasesControllerTests.CreateRenewalCase_AsApplicant_Returns201` |

### 2.4 Document Management & Reporting (Doc 05 §7, §8 / Doc 06 §7)
| Requirement ID | Requirement Description | Implementation Components | Verification Tests |
|---|---|---|---|
| **REQ-DOC-01** | Whitelist & File Size Validation | `LocalFileSystemDocumentStorageService` | `DocumentTests.Create_WithValidParameters_Succeeds` |
| **REQ-DOC-02** | Integrity Hash Verification (SHA256) | `LocalFileSystemDocumentStorageService.SaveAsync` | `DocumentsControllerTests.UploadDocument_WithValidFile_Returns201` |
| **REQ-DOC-03** | Provisional Certificate with Disclaimer | `ProvisionalDocumentGeneratorService` | `DocumentsControllerTests.GenerateProvisionalCertificate_Returns201` |
| **REQ-REP-01** | Executive Dashboard Aggregation | `GetDashboardSummaryHandler` | `DashboardAndReportsControllerTests.GetDashboardSummary_AsSupervisor_Returns200WithMetrics` |
| **REQ-REP-02** | Audited Case Report CSV Export | `ExportCaseReportHandler` | `DashboardAndReportsControllerTests.ExportCaseReport_AsAdmin_Returns200CsvAndAudits` |

### 2.5 Security & Operational Hardening (Doc 06 §9 / Doc 07 §14)
| Requirement ID | Requirement Description | Implementation Components | Verification Tests |
|---|---|---|---|
| **REQ-SEC-01** | Defensive Security Response Headers | `SecurityHeadersMiddleware` | `SecurityHardeningTests.SecurityHeaders_ArePresent_OnResponses` |
| **REQ-SEC-02** | Authentication Rate Limiting | `AddRateLimiter` (`auth-policy`) | Configured and validated in `AuthController` |
| **REQ-SEC-03** | Complete Database Index Coverage | 58 Relational Foreign Key & Query Indexes | Database catalog verified against schema |
| **REQ-SEC-04** | Backup & Recovery Scripts | `scripts/backup.ps1`, `scripts/restore.ps1` | Automated pg_dump execution verified |
