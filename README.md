# TenderAlert — AI Tender Matching for South African SMMEs

WhatsApp-first AI platform that monitors the National Treasury eTenders OCDS API,
matches open tenders against SMME company profiles using an LLM, and sends
WhatsApp alerts for high-relevance matches.

## Architecture

```
backend/
  TenderAlert.Domain          Entities: Tender, SmmeProfile, TenderMatch, AlertLog, SyncRun
  TenderAlert.Application     Interfaces, OCDS DTOs, sync + matching orchestrators
  TenderAlert.Infrastructure  EF Core (SQL Server), eTenders client, Claude matching,
                              Evolution API WhatsApp, background sync service
  TenderAlert.API             ASP.NET Core 8 Web API + Swagger
frontend/                     React 18 + TypeScript + Vite + Tailwind + Zustand
```

## Data source

National Treasury eTenders OCDS API (official, public domain / PDDL license):
- Swagger: https://ocds-api.etenders.gov.za/swagger/index.html
- Endpoint: `GET /api/OCDSReleases?PageNumber=1&PageSize=500&dateFrom=2026-06-01&dateTo=2026-06-09`
- Note: excludes municipal + SOE tenders unless voluntarily shared. Supplement later.

## Getting started

### Prerequisites
- .NET 8 SDK
- Node 18+
- SQL Server (LocalDB, Docker, or Azure SQL)
- Evolution API instance (for WhatsApp) — optional for first run
- Anthropic API key (for AI matching) — optional for first run

### Backend

```bash
cd backend/TenderAlert.API
# 1. Set your connection string + API keys in appsettings.json
# 2. Restore + run (DB auto-creates in Development)
dotnet restore
dotnet run
# Swagger: http://localhost:5100/swagger
```

First data pull (the "data quality check"):
```bash
curl -X POST http://localhost:5100/api/sync/run
curl http://localhost:5100/api/tenders
```

### Frontend

```bash
cd frontend
npm install
npm run dev
# http://localhost:5173 (proxies /api to the backend on :5100)
```

### Configuration

`appsettings.json` holds **non-secret** defaults only. Secrets are never committed.

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:Default` | SQL Server connection (**required** — app won't boot without it) |
| `Anthropic:ApiKey` | LLM matching (Claude Haiku by default — cheap per call) |
| `Evolution:BaseUrl` / `ApiKey` / `InstanceName` | WhatsApp sending |
| `Sync:IntervalMinutes` | Background sync cadence (default 30) |

**Secrets — local dev** (stored outside the repo, via .NET user-secrets):
```bash
cd backend/TenderAlert.API
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;Database=TenderAlert;..."
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."
dotnet user-secrets set "Evolution:ApiKey" "..."
```

**Secrets — production**: set environment variables (double-underscore = nesting):
`ConnectionStrings__Default`, `Anthropic__ApiKey`, `Evolution__ApiKey`.

Schema is managed by EF Core migrations and applied automatically on startup.

## How the pipeline works

1. **Sync** — `TenderSyncBackgroundService` polls the OCDS API every 30 min,
   delta-fetching since the last successful run, upserting tenders by `ocid`.
2. **Pre-filter** — province / value-band / keyword gate so the LLM only scores
   plausibly relevant tenders (keeps API costs near zero).
3. **AI scoring** — `ClaudeMatchingService` returns `{score: 0-100, reason}` per
   tender-profile pair. Stored as `TenderMatch`.
4. **Alerting** — matches ≥ the profile's threshold trigger a WhatsApp message via
   Evolution API. Free tier capped at 5 alerts/month (`AlertLog` enforces it).

## MVP roadmap

- [x] eTenders OCDS sync with delta fetching
- [x] SMME profile CRUD
- [x] Pre-filter + LLM matching with reasons
- [x] WhatsApp alerts with briefing-session warnings
- [x] Tender feed + matches dashboard
- [ ] Auth (reuse SkillLoop JWT + RBAC pattern)
- [ ] Paystack billing (reuse QueueBot integration)
- [ ] Phase 2: AI bid response drafting from tender documents (OCR pipeline)
- [ ] Phase 3: compliance pack assembly
- [ ] Supplementary sources: municipal portals, CIDB

## Validation checklist (do this before building more)

1. Run a sync, check tenders/day volume → sets alert expectations
2. Sample 20 tenders: how many `documentsJson` URLs actually resolve? → Phase 2 feasibility
3. Interview 10 tender-active SMMEs: what did they pay a consultant last time?
