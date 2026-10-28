# SERVE Digital

**Business Registration and Verification Platform**  
Independent development proposal for evaluation by SERVE, I.P., Timor-Leste.

> This is an independently developed system. It is not an officially commissioned or approved SERVE service.

---

## Prerequisites

| Tool | Version | Download |
|------|---------|----------|
| .NET SDK | 10.0+ | https://dotnet.microsoft.com/download |
| Node.js | 20+ | https://nodejs.org |
| Docker Desktop | 4+ (daemon running) | https://www.docker.com/products/docker-desktop |
| Git | 2.x | https://git-scm.com |

Verify your environment:

```powershell
dotnet --version   # 10.x.x
node --version     # v20+
docker info        # should show Server information
git --version
```

---

## Local Setup (Clean Checkout)

### 1. Start PostgreSQL

```powershell
docker compose -f deployment/docker-compose.yml up -d
```

Verify it is healthy:

```powershell
docker ps  # serve-digital-db should show (healthy) on port 5433
```

### 2. Apply Database Migrations

```powershell
dotnet ef database update `
  --project src/ServeDigital.Infrastructure `
  --startup-project src/ServeDigital.Api
```

### 3. Start the API

```powershell
dotnet run --project src/ServeDigital.Api
```

Verify health endpoints:

```powershell
# Basic liveness
Invoke-WebRequest http://localhost:5000/health

# Readiness (includes PostgreSQL check)
Invoke-WebRequest http://localhost:5000/health/ready

# Detailed JSON status
Invoke-WebRequest http://localhost:5000/api/v1/health
```

Expected response from `/api/v1/health`:
```json
{
  "status": "healthy",
  "application": { "name": "SERVE Digital API", "environment": "Development" },
  "database": { "connected": true, "error": null }
}
```

### 4. Start the Frontends

Each in a separate terminal:

```powershell
cd frontend/serve-backoffice
npm install
npm run dev
```

```powershell
cd frontend/serve-portal
npm install
npm run dev
```

- Staff back office: http://localhost:3100
- Applicant business portal: http://localhost:3200

---

## Build and Test Pipeline

Run the full automated pipeline:

```powershell
.\scripts\build.ps1
```

This runs:
1. `dotnet build` — builds all 6 .NET projects
2. `dotnet test` — runs unit and integration tests
3. `npm run build` — builds the back office and portal frontends

---

## Project Structure

```
serve-digital/
├── src/
│   ├── ServeDigital.Api/           # ASP.NET Core Web API (entry point)
│   ├── ServeDigital.Application/   # Use cases and application services
│   ├── ServeDigital.Domain/        # Domain entities and business rules
│   └── ServeDigital.Infrastructure/# EF Core, PostgreSQL, persistence
├── tests/
│   ├── ServeDigital.UnitTests/     # xUnit domain/application tests
│   └── ServeDigital.IntegrationTests/ # WebApplicationFactory API tests
├── frontend/
│   ├── serve-backoffice/           # Staff back office (Next.js, TailAdmin), port 3100
│   └── serve-portal/               # Applicant business portal (Next.js), port 3200
├── deployment/
│   ├── docker-compose.yml          # PostgreSQL 17 development container
│   └── .env.example                # Environment variable template
├── docs/
│   └── requirements/               # SD-DOC-01 through SD-DOC-07
├── scripts/
│   └── build.ps1                   # Automated build and test pipeline
└── ServeDigital.slnx               # .NET 10 solution file
```

---

## Architecture

**Modular monolith** per SD-DOC-06 (Technical Design, ADR-001):

- `Domain` has no dependencies on other layers
- `Application` depends on `Domain` only
- `Infrastructure` implements persistence (EF Core + PostgreSQL)
- `Api` wires everything together and handles HTTP
- Frontend communicates exclusively through `/api/v1/*` endpoints

---

## Configuration

**Development credentials** are in `appsettings.Development.json` — suitable only for local development. Production credentials must be supplied via environment variables or a secrets manager and must never be committed to source control.

Key settings:

| Setting | Development default |
|---------|---------------------|
| PostgreSQL port | 5433 (avoids collision with native PostgreSQL) |
| API port | http://localhost:5000 |
| Back office port | http://localhost:3100 |
| Applicant portal port | http://localhost:3200 |
| ASPNETCORE_ENVIRONMENT | Development |

---

## Database Migrations

Create a new migration after model changes:

```powershell
dotnet ef migrations add <MigrationName> `
  --project src/ServeDigital.Infrastructure `
  --startup-project src/ServeDigital.Api `
  --output-dir Persistence/Migrations
```

Apply to the database:

```powershell
dotnet ef database update `
  --project src/ServeDigital.Infrastructure `
  --startup-project src/ServeDigital.Api
```

---

## Known Issues / Notes

- `EF tools version '10.0.10' is older than runtime '10.0.13'` — warning only; does not affect function. Update global EF tools with `dotnet tool update --global dotnet-ef` when available.
- Port 5432 is occupied by a native PostgreSQL 14 Windows service; Docker container uses **5433** to avoid the conflict.
- A native PostgreSQL 14 service is running on port 5432 on this machine. The SERVE Digital container uses port 5433 exclusively.

---

## Milestone Status

| Milestone | Status |
|-----------|--------|
| **M1 — Reproducible Application Foundation** | ✅ Complete |
| M2 — Domain Model and Persistent Database | Pending |
| M3 — Identity, Permissions, and Audit | Pending |
| M4 — Business Registry | Pending |
| M5 — Core Registration Workflow | Pending |

---

## Legal Notice

SERVE Digital is an independently developed system. It is not an official SERVE, I.P. product. No registration records produced by this system are legally effective unless the necessary institutional approvals, legal basis, and operational controls have been established.
