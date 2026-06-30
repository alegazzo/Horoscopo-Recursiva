# Horoscopo Challenge — Claude Code Configuration

## Project Context
Full-stack horoscope challenge for Recursiva S.R.L. technical interview.
Stack: .NET 10 API + Angular 21 SPA + SQL Server. Clean Architecture + DDD.

Source of truth: **docs/spec.md**. Read it before any implementation task.

---

## Tech Stack

| Layer       | Technology                                          |
|-------------|-----------------------------------------------------|
| Backend     | .NET 10, C# 14, ASP.NET Core Minimal/Controller API |
| ORM         | EF Core 10 + SQL Server                             |
| Auth        | ASP.NET Core Identity + JWT Bearer                  |
| Frontend    | Angular 21 standalone, zoneless, signals            |
| UI          | Angular Material 21                                 |
| Tests       | xUnit + NSubstitute + Shouldly                      |
| Mediator    | Custom IDispatcher (~50 lines, see docs/adr/0005)   |
| Mapping     | Mapster (free license alternative to AutoMapper)    |

---

## Solution Structure

```
src/
  Horoscopo.Domain/          # Entities, Value Objects, Domain Events, Interfaces
  Horoscopo.Application/     # Commands, Queries, Handlers, DTOs, IDispatcher
  Horoscopo.Infrastructure/  # EF Core, Identity, JWT, API client, caching
  Horoscopo.Api/             # Controllers, middleware, DI wiring
frontend/
  horoscopo-web/             # Angular 21 standalone app
tests/
  Horoscopo.Domain.Tests/
  Horoscopo.Application.Tests/
  Horoscopo.Api.Tests/
```

---

## Architecture Rules (enforce strictly)

1. **Dependency direction**: Api → Infrastructure → Application → Domain
2. **Domain is pure**: zero NuGet dependencies outside BCL (no EF, no ASP.NET, no Identity)
3. **No exceptions for business failures** — use `Result<T>` / `Result` return type
4. **Value Objects**: immutable `record`, private constructor, static `Create` factory returning `Result<T>`
5. **Commands/Queries dispatched through `IDispatcher`** (custom, never MediatR)
6. **External API isolated behind interface** (`IHoroscopeApiClient` in Application, impl in Infrastructure)

---

## Naming Conventions

| Concept       | Pattern                   | Example                      |
|---------------|---------------------------|------------------------------|
| Command       | `VerbNounCommand`         | `RegisterUserCommand`        |
| Query         | `GetNounQuery`            | `GetDashboardQuery`          |
| Handler       | `VerbNounCommandHandler`  | `RegisterUserCommandHandler` |
| DTO (request) | `NounRequest`             | `RegisterRequest`            |
| DTO (response)| `NounDto`                 | `DashboardDto`               |
| Interface     | `IVerbNoun`               | `IHoroscopeApiClient`        |
| Value Object  | noun only                 | `Email`, `Username`          |
| EF migration  | PascalCase description    | `InitialCreate`              |

---

## Domain Rules (hard constraints)

- **Username is IMMUTABLE** after registration — enforced in domain entity, not just API layer
- **ZodiacSign derived from BirthDate** — pure domain logic, no external calls
- **Horoscope cache key** = `sign + date + lang` — unique constraint in `HoroscopeCache` table
- **Days until birthday** — pure calculation on `BirthDate` value object, handles year rollover

---

## DO NOT

- Reference `Infrastructure` from `Domain` — ever
- Reference `Domain` directly from `Api` (go through `Application`)
- Use **MediatR**, **AutoMapper**, **FluentAssertions**, **Moq** — license issues (see docs/adr/0004)
- Throw exceptions for expected business failures (validation, not-found, conflict)
- Allow `Username` updates in `UpdateProfileCommandHandler`
- Call the external horoscope API without checking the DB cache first

---

## Commit Convention (Angular commit spec)

```
feat:     new feature
fix:      bug fix
chore:    tooling, config, deps
test:     tests only
docs:     documentation
refactor: no behavior change
```

---

## Running the project

```bash
# Backend
cd src/Horoscopo.Api
dotnet run

# Frontend
cd frontend/horoscopo-web
npm install
ng serve

# DB migrations
cd src/Horoscopo.Api
dotnet ef database update
```
