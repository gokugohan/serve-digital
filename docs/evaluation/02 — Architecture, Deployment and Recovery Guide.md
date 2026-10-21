# SD-EVAL-02 — Architecture, Deployment and Recovery Guide

**Product:** SERVE Digital  
**Document ID:** SD-EVAL-02  
**Version:** 1.0  
**Status:** Evaluation Baseline  
**Audience:** System Administrators, Infrastructure Engineers, DevOps, Technical Architects  
**Target Platform:** SERVE Digital — Business Registration and Verification Platform  
**Delivery Baseline:** Milestone M7 / M8 Complete  
**Date:** 22 October 2026  

---

## 1. Architectural Model

SERVE Digital is architected as a Clean Architecture Modular Monolith. This design was specifically chosen to maximize reliability, maintain strict transactional integrity, minimize operational overhead, and avoid the complexity and failure modes of distributed microservices.

```mermaid
flowchart TD
    subgraph ClientLayer["Client Layer"]
        WebClient["Next.js Web Frontend (Port 3000)"]
        ApiConsumer["External / Integration Clients"]
    end

    subgraph ApiLayer["API & Hosting Layer (src/ServeDigital.Api)"]
        Kestrel["Kestrel Web Server (.NET 10 LTS)"]
        SecHeaders["SecurityHeadersMiddleware"]
        RateLimiter["Rate Limiting Middleware (auth-policy)"]
        AuthMiddleware["Cookie Auth (serve.session)"]
        Controllers["Controllers (Auth, Cases, Registry, Docs, Reports)"]
    end

    subgraph AppLayer["Application Layer (src/ServeDigital.Application)"]
        Commands["CQRS Commands & Handlers"]
        Queries["CQRS Queries & Handlers"]
        Policies["Authorization Policies"]
        Interfaces["Abstractions (IApplicationDbContext, IAuditService)"]
    end

    subgraph DomainLayer["Domain Layer (src/ServeDigital.Domain)"]
        Aggregates["Aggregate Roots (BusinessRecord, RegistrationCase, Document)"]
        Entities["Entities (CaseStatusHistory, CorrectionRequest, Notification)"]
        Enums["Domain Enums (CaseStatus, BusinessType, etc.)"]
    end

    subgraph InfraLayer["Infrastructure Layer (src/ServeDigital.Infrastructure)"]
        EFDbContext["ApplicationDbContext (EF Core 10)"]
        AuditInterceptor["AuditableEntityInterceptor"]
        IdentityStores["ASP.NET Core Identity (PostgreSQL)"]
        DocStorage["LocalFileSystemDocumentStorageService"]
        HangfireEngine["Hangfire Background Processing Engine"]
    end

    subgraph DbLayer["Data Storage Layer"]
        Postgres["PostgreSQL 14 (Port 5432)"]
    end

    WebClient --> Kestrel
    ApiConsumer --> Kestrel
    Kestrel --> SecHeaders
    SecHeaders --> RateLimiter
    RateLimiter --> AuthMiddleware
    AuthMiddleware --> Controllers
    Controllers --> Commands & Queries
    Commands & Queries --> DomainLayer
    Commands & Queries --> Interfaces
    Interfaces -.-> InfraLayer
    InfraLayer --> Postgres
    HangfireEngine --> Postgres
```

---

## 2. Database Schema Architecture

The database is partitioned into domain-specific schemas within a single relational database (`servedigital`):

| Schema | Purpose | Primary Tables |
|---|---|---|
| **`registry`** | Persistent official business register | `BusinessRecords`, `BusinessRecordHistories`, `BusinessActivities`, `BusinessRepresentatives` |
| **`cases`** | End-to-end case workflows & decisions | `RegistrationCases`, `CaseAssignments`, `CaseStatusHistories`, `CompletenessReviews`, `CorrectionRequests`, `CorrectionItems`, `ReviewRecords`, `DecisionRecords` |
| **`documents`** | Document metadata & versioning | `Documents`, `DocumentVersions` |
| **`identity`** | Users, roles, and session security | `Users`, `Roles`, `UserRoles`, `UserClaims`, `RoleClaims`, `UserLogins`, `UserTokens` |
| **`governance`** | Institutional compliance & audit trail | `AuditEvents` |
| **`operations`** | Asynchronous notifications & alerts | `Notifications` |
| **`hangfire`** | Scheduled and background task state | `job`, `state`, `server`, `hash`, `counter`, etc. |

### Index Strategy
All 58 indexes across foreign keys, status filters, date ranges, and unique constraints are established and validated in code and migrations.

---

## 3. Network and Port Configuration

| Service | Port | Protocol | Binding | Purpose |
|---|---|---|---|---|
| **API (HTTP)** | 5000 | HTTP/1.1, HTTP/2 | `127.0.0.1` | Local development API |
| **API (HTTPS)** | 5001 | HTTPS / TLS | `127.0.0.1` | Staging / Local HTTPS |
| **Next.js Web** | 3000 | HTTP | `0.0.0.0` | Frontend web interface |
| **PostgreSQL** | 5432 | TCP (PostgreSQL) | `127.0.0.1` | Native local database service |
| **Docker PG (Alt)** | 5433 | TCP (PostgreSQL) | `127.0.0.1` | Isolated containerized alternative |

---

## 4. Backup, Restore, and Disaster Recovery Procedures

### 4.1 Automated Backup Script
Run the automated backup script from PowerShell:

```powershell
# Default parameters back up 'servedigital' from localhost:5432 into ../backups/
powershell -ExecutionPolicy Bypass -File scripts\backup.ps1
```

The script:
1. Validates `pg_dump.exe` availability.
2. Creates the `backups/` directory if missing.
3. Produces a compressed custom-format binary dump (`.dump`) containing schema definitions, data, and indexes.
4. Outputs the timestamped archive path and file size.

### 4.2 Database Restore Procedure
To restore from an existing archive:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\restore.ps1 -DumpFile "backups\servedigital_YYYYMMDD_HHMMSS.dump"
```

The script:
1. Validates `pg_restore.exe`.
2. Connects to the target database with `--clean` and `--if-exists` flags.
3. Drops existing objects and rebuilds all schemas, tables, constraints, and rows in transactional order.

---

## 5. Health Monitoring & Operational Endpoints

| Endpoint | Method | Authentication | Response / Function |
|---|---|---|---|
| `/health` | GET | Anonymous | Minimal HTTP 200 health status check (Liveness). |
| `/health/ready` | GET | Anonymous | Readiness probe; pings PostgreSQL and verifies migration health. |
| `/api/v1/health` | GET | Anonymous | Detailed JSON telemetry including DB connectivity, application uptime, and environment metadata. |
| `/admin/jobs` | GET | Administrator Role | Interactive Hangfire dashboard for monitoring background tasks, retries, and worker queues. |
