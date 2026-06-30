# Horoscopo — Recursiva S.R.L. Technical Challenge

Full-stack horoscope application built as a technical interview challenge.

## Stack

| Layer      | Technology                                            |
|------------|-------------------------------------------------------|
| Backend    | .NET 10, ASP.NET Core, EF Core 10, SQL Server LocalDB |
| Auth       | ASP.NET Core Identity + JWT Bearer                    |
| Frontend   | Angular 21 (standalone, **zoneless**, signals)        |
| UI         | Angular Material 21                                   |
| Tests      | xUnit + NSubstitute + Shouldly (99 tests)             |
| Mediator   | Custom `IDispatcher` — ~15 lines, no MediatR          |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 24+](https://nodejs.org/)
- SQL Server LocalDB (ships with Visual Studio) or SQL Server Express

## Quick Start

### 1. Backend

```bash
# Apply DB migrations (creates HoroscopoDB on LocalDB)
dotnet ef database update \
  --project src/Horoscopo.Infrastructure \
  --startup-project src/Horoscopo.Api

# Start API on http://localhost:5101
dotnet run --project src/Horoscopo.Api
```

Swagger UI: `http://localhost:5101/swagger`

### 2. Frontend

```bash
cd frontend/horoscopo-web
npm install
npx @angular/cli@21 serve
```

App: `http://localhost:4200`

### 3. Tests

```bash
dotnet test        # 99 tests: 64 domain + 20 application + 15 integration
```

## Configuration

`src/Horoscopo.Api/appsettings.json` (already filled for local dev):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HoroscopoDB;..."
  },
  "JwtOptions": {
    "Secret": "horoscopo-super-secret-key-minimum-32-chars!!",
    "Issuer": "horoscopo-api",
    "Audience": "horoscopo-web",
    "ExpiryHours": 1
  }
}
```

> **Production**: rotate `JwtOptions.Secret` and move to environment variables or Azure Key Vault.

## Architecture

```
┌────────────────────────────────────────────┐
│   Angular 21 SPA  (localhost:4200)          │
│   Standalone · Zoneless · Signals           │
└──────────────────────┬─────────────────────┘
                       │ HTTP + JWT Bearer
┌──────────────────────▼─────────────────────┐
│   ASP.NET Core API  (localhost:5101)        │
│                                             │
│  Horoscopo.Api          ← controllers,      │
│    └─ Horoscopo.Application  ← CQRS/IDisp  │
│         └─ Horoscopo.Infrastructure  ← EF  │
│              └─ Horoscopo.Domain    ← pure  │
└───────────────┬──────────────────┬──────────┘
                │                  │
        ┌───────▼──────┐  ┌────────▼──────────┐
        │  SQL Server  │  │ newastro.vercel.app │
        │  (LocalDB)   │  │ (Horoscope API)     │
        └──────────────┘  └────────────────────┘
```

**Dependency rule**: Api → Infrastructure → Application → Domain (never reversed)

## API Endpoints

| Method | Path                  | Auth | Status codes        | Description                         |
|--------|-----------------------|------|---------------------|-------------------------------------|
| POST   | `/api/auth/register`  | —    | 201 / 409 / 400     | Register; 409 on duplicate email/user |
| POST   | `/api/auth/login`     | —    | 200 / 401           | Login; returns JWT + UserDto         |
| GET    | `/api/dashboard`      | JWT  | 200 / 401 / 503     | Zodiac sign + horoscope + birthday   |
| GET    | `/api/profile`        | JWT  | 200 / 401           | View profile                         |
| PUT    | `/api/profile`        | JWT  | 200 / 400 / 401     | Update email/birthDate (not username)|

## Key Design Decisions

| Decision | Choice | Reason |
|----------|--------|--------|
| Mediator | Custom `IDispatcher` | MediatR changed to commercial license in 2025 |
| Mapping | Mapster | AutoMapper changed to commercial license in 2025 |
| Test mocks | NSubstitute | Moq changed to commercial license in 2025 |
| Test assertions | Shouldly | FluentAssertions changed to commercial license |
| Username | Immutable | Enforced at domain entity level, not just API |
| ZodiacSign | Derived from BirthDate | Pure domain logic, zero external calls |
| Horoscope cache | 2-level: `IMemoryCache` + DB | Survives restarts; first user per sign/day pays one API call |
| Change detection | `provideZonelessChangeDetection()` | Angular 21 zoneless — no Zone.js dependency |

See [docs/adr/](docs/adr/) for full Architecture Decision Records.

## Project Structure

```
src/
  Horoscopo.Domain/         # Entities, Value Objects, domain interfaces
  Horoscopo.Application/    # Commands, Queries, Handlers, IDispatcher, DTOs
  Horoscopo.Infrastructure/ # EF Core, Identity, JWT, HTTP client, cache
  Horoscopo.Api/            # Controllers, middleware, Program.cs
frontend/
  horoscopo-web/            # Angular 21 SPA
tests/
  Horoscopo.Domain.Tests/        # 64 unit tests
  Horoscopo.Application.Tests/   # 20 unit tests (NSubstitute mocks)
  Horoscopo.Api.Tests/           # 15 integration tests (WebApplicationFactory)
docs/
  spec.md        # Full technical specification
  PLAN.md        # 11-phase action plan
  DEFENSE.md     # Interview defense speech + Q&A
  adr/           # Architecture Decision Records (0001–0005)
```
