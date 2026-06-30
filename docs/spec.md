# Horoscopo Challenge — Technical Specification

**Version**: 1.0  
**Source**: Challenge PDF Rev 1.0 — Recursiva S.R.L.  
**Date**: 2026-06-29

---

## 1. Functional Requirements

| ID   | Requirement                                                                 | Source (PDF)     |
|------|-----------------------------------------------------------------------------|------------------|
| RF-1 | User registers with: username, email, date of birth, password              | §3               |
| RF-2 | Registered user logs in and receives a token (JWT)                         | §3               |
| RF-3 | Dashboard shows: today's horoscope for user's zodiac sign                  | §1               |
| RF-4 | Dashboard shows: user's zodiac sign (derived from birth date)              | §1               |
| RF-5 | Dashboard shows: days until user's next birthday                           | §1               |
| RF-6 | User can view their profile (all registration fields)                      | §3               |
| RF-7 | User can update profile (all fields EXCEPT username)                       | §3               |
| RF-8 | All dashboard/profile endpoints require authentication                     | §3               |
| RF-9 | Horoscope calls to external API are cached (same sign+date = same result)  | §3               |
| RF-10| Deliver via shared Git repository with README                              | §4               |

---

## 2. Architecture — Clean Architecture + DDD

```
┌─────────────────────────────────────────────────────┐
│  Horoscopo.Api  (ASP.NET Core Controllers / Minimal) │
├─────────────────────────────────────────────────────┤
│  Horoscopo.Infrastructure                            │
│  (EF Core, Identity, JWT, HTTP client, Cache)        │
├─────────────────────────────────────────────────────┤
│  Horoscopo.Application                               │
│  (Commands, Queries, Handlers, DTOs, Interfaces)     │
├─────────────────────────────────────────────────────┤
│  Horoscopo.Domain                                    │
│  (Entities, Value Objects, Domain Interfaces)        │
└─────────────────────────────────────────────────────┘
```

**Dependency Rule**: each layer only references the layer directly below it.  
Domain references nothing. Application references Domain. Infrastructure references Application+Domain. Api references Infrastructure.

---

## 3. Domain Model

### Aggregate Root: `User`

```
User
├── Id               : Guid
├── Username         : Username (VO, immutable)
├── Email            : Email (VO)
├── BirthDate        : BirthDate (VO)
├── PasswordHash     : string (managed by Identity)
├── ZodiacSign       : ZodiacSign (derived from BirthDate, computed once)
├── DaysUntilBirthday() : int
└── UpdateProfile(email, birthDate) : Result
```

### Value Objects

| VO          | Validation                                    |
|-------------|-----------------------------------------------|
| `Username`  | 3–50 chars, alphanumeric + underscore, not empty |
| `Email`     | valid email format                            |
| `BirthDate` | date in the past, min age 13, max age 120     |
| `ZodiacSign`| enum-backed, derived from month/day of birth  |

### ZodiacSign Calculation (pure domain logic)

```
Aries:       Mar 21 – Apr 19
Taurus:      Apr 20 – May 20
Gemini:      May 21 – Jun 20
Cancer:      Jun 21 – Jul 22
Leo:         Jul 23 – Aug 22
Virgo:       Aug 23 – Sep 22
Libra:       Sep 23 – Oct 22
Scorpio:     Oct 23 – Nov 21
Sagittarius: Nov 22 – Dec 21
Capricorn:   Dec 22 – Jan 19
Aquarius:    Jan 20 – Feb 18
Pisces:      Feb 19 – Mar 20
```

`ZodiacSign` also holds the API string (English, lowercase): `aries`, `taurus`, etc.

### Entity: `HoroscopeCache`

```
HoroscopeCache
├── Id        : Guid
├── Sign      : string  (e.g. "aries")
├── Date      : DateOnly
├── Lang      : string  (e.g. "es")
├── Content   : string  (raw horoscope text)
└── CreatedAt : DateTime
```

Unique constraint: `(Sign, Date, Lang)`.

---

## 4. Application Layer — CQRS

### Commands

| Command                | Handler                        | Returns           |
|------------------------|--------------------------------|-------------------|
| `RegisterUserCommand`  | `RegisterUserCommandHandler`   | `Result<UserDto>` |
| `LoginCommand`         | `LoginCommandHandler`          | `Result<TokenDto>`|
| `UpdateProfileCommand` | `UpdateProfileCommandHandler`  | `Result<UserDto>` |

### Queries

| Query                  | Handler                        | Returns              |
|------------------------|--------------------------------|----------------------|
| `GetDashboardQuery`    | `GetDashboardQueryHandler`     | `Result<DashboardDto>`|
| `GetProfileQuery`      | `GetProfileQueryHandler`       | `Result<UserDto>`    |

### Custom IDispatcher (no MediatR)

```csharp
public interface IRequest<TResponse> { }
public interface IHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken ct);
}
public interface IDispatcher
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}
```

### Result<T> Pattern

```csharp
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public static Result<T> Success(T value) => ...
    public static Result<T> Failure(string error) => ...
}
```

---

## 5. Infrastructure Layer

### 5.1 Persistence — EF Core 10 + SQL Server

**DbContext**: `AppDbContext` (inherits `IdentityDbContext<AppUser>`)

**AppUser** extends `IdentityUser<Guid>`:
```
AppUser
├── BirthDate : DateOnly
└── ZodiacSign : string
```

`Username` immutability enforced at domain level AND by `AppUser` not exposing a public setter for `UserName` in update flows.

### 5.2 Auth — ASP.NET Core Identity + JWT

- `IdentityUser<Guid>` extended to `AppUser`
- Password hashing via Identity default (PBKDF2)
- JWT Bearer token: expiry 1 hour, signing key from `appsettings.json`
- Claims: `sub` (userId), `email`, `username`

### 5.3 External Horoscope API (ACL)

**Interface** (Application layer):
```csharp
public interface IHoroscopeApiClient
{
    Task<Result<string>> GetHoroscopeAsync(string sign, DateOnly date, string lang, CancellationToken ct);
}
```

**Implementation** (Infrastructure layer):
- POST `https://newastro.vercel.app`
- Body: `{ "sign": "Libra", "date": "2025-01-15", "lang": "es" }`
- Extracts `horoscope` field from JSON response
- Handles HTTP errors gracefully (returns `Result.Failure`)
- Does NOT use the `icon` field (it points to localhost — broken)

### 5.4 Caching Strategy (RF-9)

**Two-level cache**:
1. `IMemoryCache` — in-process, TTL until end of day (fast path)
2. `HoroscopeCache` DB table — survives restarts (slow path)

**Flow**:
```
GetDashboard →
  1. Check IMemoryCache(sign+date+lang)
     → HIT: return cached text
  2. Check HoroscopeCache DB table
     → HIT: populate IMemoryCache, return text
  3. Call external API
     → OK: save to DB + IMemoryCache, return text
     → FAIL: return error Result
```

Cache key: `$"horoscope:{sign}:{date:yyyy-MM-dd}:{lang}"`

---

## 6. API Layer

### Endpoints

| Method | Route                       | Auth | Description                     |
|--------|-----------------------------|------|---------------------------------|
| POST   | `/api/auth/register`        | No   | Register new user               |
| POST   | `/api/auth/login`           | No   | Login, returns JWT              |
| GET    | `/api/dashboard`            | JWT  | Horoscope + sign + days         |
| GET    | `/api/profile`              | JWT  | Get user profile                |
| PUT    | `/api/profile`              | JWT  | Update profile (not username)   |

### DTOs

```json
// POST /api/auth/register
{
  "username": "johndoe",
  "email": "john@example.com",
  "birthDate": "1990-06-15",
  "password": "MyP@ssw0rd!"
}

// POST /api/auth/login
{ "email": "john@example.com", "password": "MyP@ssw0rd!" }

// GET /api/dashboard response
{
  "username": "johndoe",
  "zodiacSign": "Gemini",
  "daysUntilBirthday": 350,
  "horoscope": "Hoy es un buen día para...",
  "date": "2026-06-29"
}

// PUT /api/profile (username NOT accepted)
{
  "email": "newemail@example.com",
  "birthDate": "1990-06-15",
  "currentPassword": "old",
  "newPassword": "new"
}
```

---

## 7. Database Schema

```sql
-- Extended Identity users table
CREATE TABLE AspNetUsers (
    Id            UNIQUEIDENTIFIER PRIMARY KEY,
    UserName      NVARCHAR(50)  NOT NULL UNIQUE,
    NormalizedUserName NVARCHAR(50) NOT NULL UNIQUE,
    Email         NVARCHAR(256) NOT NULL UNIQUE,
    NormalizedEmail NVARCHAR(256) NOT NULL UNIQUE,
    PasswordHash  NVARCHAR(MAX) NOT NULL,
    BirthDate     DATE NOT NULL,
    ZodiacSign    NVARCHAR(20) NOT NULL,
    -- standard Identity columns...
);

CREATE TABLE HoroscopeCache (
    Id        UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Sign      NVARCHAR(20)  NOT NULL,
    Date      DATE          NOT NULL,
    Lang      NVARCHAR(5)   NOT NULL,
    Content   NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_HoroscopeCache UNIQUE (Sign, Date, Lang)
);
```

---

## 8. NuGet Packages

### Backend

| Package                                              | Purpose                    |
|------------------------------------------------------|----------------------------|
| `Microsoft.AspNetCore.Authentication.JwtBearer`      | JWT middleware             |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore`  | Identity + EF Core         |
| `Microsoft.EntityFrameworkCore.SqlServer`            | SQL Server provider        |
| `Microsoft.EntityFrameworkCore.Tools`                | EF migrations              |
| `Mapster`                                            | Object mapping (MIT)       |
| `Swashbuckle.AspNetCore`                             | Swagger/OpenAPI            |
| `xunit` + `xunit.runner.visualstudio`                | Tests                      |
| `NSubstitute`                                        | Mocking (MIT)              |
| `Shouldly`                                           | Assertions (MIT)           |
| `Microsoft.AspNetCore.Mvc.Testing`                   | Integration tests          |

### Frontend (Angular 21)

| Package                              | Purpose                    |
|--------------------------------------|----------------------------|
| `@angular/material`                  | UI components              |
| `@angular/cdk`                       | Component primitives       |

---

## 9. External API Contract

**URL**: `POST https://newastro.vercel.app`

**Request**:
```json
{ "sign": "Libra", "date": "2026-06-29", "lang": "es" }
```

**Response** (relevant fields):
```json
{
  "horoscope": "Hoy el planeta...",
  "sign": "Libra",
  "date": "2026-06-29"
}
```

**Known issues** (detected from repo inspection):
- `icon` field returns `http://127.0.0.1:5000/...` (broken) — do not use
- Translation quality for `lang` is inconsistent — acceptable for this challenge
- Sign names must be capitalized English: `Aries`, `Taurus`, `Gemini`, etc.

---

## 10. Angular 21 Frontend

### Architecture
- **Standalone components** (no NgModules)
- **Zoneless** (`provideExperimentalZonelessChangeDetection()`)
- **Signals** for state (`signal`, `computed`, `effect`)
- **Inject** function instead of constructor injection
- **HttpClient** with `provideHttpClient(withInterceptors([authInterceptor]))`

### Routes
```
/auth/register  → RegisterComponent (public)
/auth/login     → LoginComponent (public)
/dashboard      → DashboardComponent (auth guard)
/profile        → ProfileComponent (auth guard)
```

### Auth Flow
- JWT stored in `localStorage` (simple, fits challenge scope)
- `authInterceptor` adds `Authorization: Bearer <token>` header
- `authGuard` (functional) redirects to `/auth/login` if no token

### Services
- `AuthService` — register, login, logout, currentUser signal
- `DashboardService` — get dashboard data
- `ProfileService` — get/update profile

---

## 11. Non-Functional Requirements

| Concern       | Decision                                                     |
|---------------|--------------------------------------------------------------|
| Caching       | IMemoryCache + DB (RF-9, see §5.4)                          |
| Auth          | JWT, 1-hour expiry, no refresh tokens (scope)               |
| CORS          | Allow Angular dev origin in development                     |
| Validation    | FluentValidation-style via domain Value Object factories    |
| Error handling| Global exception middleware, consistent `ProblemDetails`    |
| Logging       | `ILogger<T>` built-in, structured logging                   |
| Swagger       | Available at `/swagger` in development                      |
