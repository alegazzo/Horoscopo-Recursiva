# Horoscopo Challenge — Action Plan

**Methodology**: SDD (Spec-Driven Development). Commit after each phase. Clear context between phases.  
**Source of truth**: `docs/spec.md`  
**Estimated phases**: 11

---

## How to use this plan

1. Open a new Claude Code session (or `/clear` to reset context)
2. Paste the prompt for the current phase exactly as written
3. Review the output, run tests, fix issues
4. Commit: `git add -A && git commit -m "<phase commit message>"`
5. Move to the next phase

---

## Phase 0 — Solution Scaffold

**Goal**: Create the .NET 10 solution structure with all projects and references.

**Prompt**:
```
Read docs/spec.md and CLAUDE.md first.

Create the .NET 10 solution scaffold:

1. Solution file: Horoscopo.sln
2. Projects (dotnet new):
   - src/Horoscopo.Domain        → classlib, net10.0
   - src/Horoscopo.Application   → classlib, net10.0
   - src/Horoscopo.Infrastructure → classlib, net10.0
   - src/Horoscopo.Api           → webapi, net10.0
   - tests/Horoscopo.Domain.Tests       → xunit, net10.0
   - tests/Horoscopo.Application.Tests  → xunit, net10.0
   - tests/Horoscopo.Api.Tests          → xunit, net10.0
3. Project references:
   - Application → Domain
   - Infrastructure → Application, Domain
   - Api → Infrastructure, Application
   - *.Tests → their respective src project
4. NuGet packages per docs/spec.md §8 (Backend section)
5. Add .gitignore for .NET + Angular + VS/Rider
6. Create Directory.Build.props with Nullable=enable, TreatWarningsAsErrors=true, ImplicitUsings=enable

Commit: "chore: solution scaffold"
```

---

## Phase 1 — Domain Layer

**Goal**: Build all domain entities, value objects, and interfaces. Zero external dependencies.

**Prompt**:
```
Read docs/spec.md §3 (Domain Model) and CLAUDE.md.

Implement the Domain layer in src/Horoscopo.Domain/:

1. Result<T> and Result pattern (Horoscopo.Domain/Common/Result.cs)

2. Value Objects (Horoscopo.Domain/ValueObjects/):
   - Username: 3-50 chars, alphanumeric + underscore, immutable record
   - Email: valid email format
   - BirthDate: past date, min age 13, max 120 years
   - ZodiacSign: enum with all 12 signs + ToApiString() (English lowercase) + static FromBirthDate(DateOnly)
     Use the date ranges from spec.md §3 (ZodiacSign Calculation section)
   Each VO: private constructor, static Create() returning Result<VO>

3. Entity: User (Horoscopo.Domain/Entities/User.cs)
   - Properties per spec.md §3
   - Static Create() factory
   - UpdateProfile(email, birthDate): Result — updates Email and BirthDate, recalculates ZodiacSign
   - DaysUntilBirthday(DateOnly today): int — handles year rollover correctly
   - Username has NO public setter (enforced immutability)

4. Entity: HoroscopeCache (Horoscopo.Domain/Entities/HoroscopeCache.cs)
   - Properties per spec.md §3

5. Domain interfaces (Horoscopo.Domain/Interfaces/):
   - IUserRepository: GetByIdAsync, GetByEmailAsync, GetByUsernameAsync, ExistsAsync(email/username)
   - IHoroscopeCacheRepository: GetAsync(sign, date, lang), SaveAsync

6. Unit tests in tests/Horoscopo.Domain.Tests/:
   - ZodiacSign.FromBirthDate for each of the 12 signs (boundary tests)
   - User.DaysUntilBirthday (normal + today is birthday + past birthday this year)
   - Value Object validations (valid + each invalid case)

Commit: "feat: domain layer — entities, value objects, domain interfaces"
```

---

## Phase 2 — Application Layer

**Goal**: CQRS commands/queries, custom dispatcher, DTOs, and application interfaces.

**Prompt**:
```
Read docs/spec.md §4 (Application Layer) and CLAUDE.md.

Implement the Application layer in src/Horoscopo.Application/:

1. Custom mediator (Horoscopo.Application/Dispatcher/):
   - IRequest<TResponse> marker interface
   - IHandler<TRequest, TResponse> interface
   - ServiceLocatorDispatcher: IDispatcher — resolves handlers from IServiceProvider

2. DTOs (Horoscopo.Application/DTOs/):
   - RegisterRequest, LoginRequest
   - UpdateProfileRequest (no Username field)
   - UserDto (Id, Username, Email, BirthDate, ZodiacSign)
   - TokenDto (AccessToken, ExpiresAt, User: UserDto)
   - DashboardDto (Username, ZodiacSign, DaysUntilBirthday, Horoscope, Date)

3. Application interfaces (Horoscopo.Application/Interfaces/):
   - IAuthService: CreateUserAsync, CheckPasswordAsync, GenerateTokenAsync
   - IHoroscopeApiClient: GetHoroscopeAsync(sign, date, lang) → Result<string>
   - IHoroscopeService: GetOrFetchAsync(sign, date, lang) → Result<string>
     (this is the cache-aware orchestration service)

4. Commands (Horoscopo.Application/Commands/):
   - RegisterUserCommand + RegisterUserCommandHandler
   - LoginCommand + LoginCommandHandler
   - UpdateProfileCommand + UpdateProfileCommandHandler
     (enforces: username field not updated even if provided)

5. Queries (Horoscopo.Application/Queries/):
   - GetDashboardQuery + GetDashboardQueryHandler
   - GetProfileQuery + GetProfileQueryHandler

6. Unit tests for handlers in tests/Horoscopo.Application.Tests/ using NSubstitute + Shouldly:
   - RegisterUserCommandHandler: success, duplicate email, duplicate username
   - UpdateProfileCommandHandler: success, username not changed
   - GetDashboardQueryHandler: success with cache hit, success with API call

Commit: "feat: application layer — CQRS, dispatcher, handlers"
```

---

## Phase 3 — Infrastructure Layer

**Goal**: EF Core, Identity, JWT, external API client, caching.

**Prompt**:
```
Read docs/spec.md §5 (Infrastructure Layer) and CLAUDE.md.

Implement the Infrastructure layer in src/Horoscopo.Infrastructure/:

1. EF Core (Horoscopo.Infrastructure/Persistence/):
   - AppUser : IdentityUser<Guid> — add BirthDate (DateOnly) and ZodiacSign (string) props
   - AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
     - DbSet<HoroscopeCache> HoroscopeCache
     - OnModelCreating: unique constraint on HoroscopeCache(Sign, Date, Lang)
     - DateOnly mapping for SQL Server (value converter)
   - UserRepository : IUserRepository (uses AppDbContext + UserManager<AppUser>)
   - HoroscopeCacheRepository : IHoroscopeCacheRepository

2. Auth + JWT (Horoscopo.Infrastructure/Auth/):
   - IdentityAuthService : IAuthService
     - CreateUserAsync: uses UserManager, maps domain User → AppUser
     - CheckPasswordAsync: uses SignInManager
     - GenerateTokenAsync: creates JWT with claims (sub, email, username), reads config from JwtOptions
   - JwtOptions record (Secret, Issuer, Audience, ExpiryHours)

3. External API (Horoscopo.Infrastructure/ExternalApis/):
   - NewAstroApiClient : IHoroscopeApiClient
     - Uses IHttpClientFactory
     - POST https://newastro.vercel.app with body { sign, date, lang }
     - Extracts "horoscope" field from response
     - Returns Result.Failure on HTTP errors or missing field
     - Does NOT use the "icon" field

4. Caching service (Horoscopo.Infrastructure/Services/):
   - HoroscopeService : IHoroscopeService
     - Implements two-level cache from spec.md §5.4
     - IMemoryCache TTL: until midnight of the cached day

5. DI Extension (Horoscopo.Infrastructure/DependencyInjection.cs):
   - AddInfrastructure(IServiceCollection, IConfiguration) extension method
   - Registers DbContext, Identity, repositories, auth service, HttpClient, cache service

Commit: "feat: infrastructure layer — EF Core, Identity, JWT, horoscope client, cache"
```

---

## Phase 4 — API Layer + Middleware

**Goal**: Controllers, global error handling, Swagger, CORS, JWT config.

**Prompt**:
```
Read docs/spec.md §6 (API Layer) and CLAUDE.md.

Implement the API layer in src/Horoscopo.Api/:

1. Controllers (Horoscopo.Api/Controllers/):
   - AuthController: POST /api/auth/register, POST /api/auth/login
   - DashboardController: GET /api/dashboard [Authorize]
   - ProfileController: GET /api/profile [Authorize], PUT /api/profile [Authorize]
   Each controller: inject IDispatcher, return appropriate HTTP status codes
   - Register: 201 Created on success, 409 Conflict on duplicate, 400 on validation
   - Login: 200 + TokenDto on success, 401 on invalid credentials
   - Dashboard: 200 + DashboardDto
   - Profile GET: 200 + UserDto
   - Profile PUT: 200 + UserDto on success, 400 on validation

2. Middleware (Horoscopo.Api/Middleware/):
   - ExceptionMiddleware: catches unhandled exceptions, returns RFC 7807 ProblemDetails
     (never expose stack traces in production)

3. Program.cs:
   - services.AddInfrastructure(config)
   - Register all handlers with DI for ServiceLocatorDispatcher
   - AddAuthentication with JWT Bearer (read JwtOptions from appsettings)
   - AddAuthorization
   - AddSwaggerGen with JWT security definition (Bearer scheme)
   - UseExceptionMiddleware
   - CORS: allow http://localhost:4200 in development
   - Map controllers

4. appsettings.json:
   {
     "ConnectionStrings": { "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HoroscopoDB;..." },
     "JwtOptions": { "Secret": "CHANGE_ME_32_CHARS_MINIMUM_KEY!!", "Issuer": "horoscopo-api", "Audience": "horoscopo-web", "ExpiryHours": 1 }
   }

5. EF Core migration:
   dotnet ef migrations add InitialCreate --project src/Horoscopo.Infrastructure --startup-project src/Horoscopo.Api
   dotnet ef database update --project src/Horoscopo.Infrastructure --startup-project src/Horoscopo.Api

Commit: "feat: api layer — controllers, middleware, swagger, migrations"
```

---

## Phase 5 — Integration Tests

**Goal**: End-to-end tests against a real in-memory or localdb database.

**Prompt**:
```
Read docs/spec.md and CLAUDE.md.

Add integration tests to tests/Horoscopo.Api.Tests/ using WebApplicationFactory:

1. Setup: CustomWebApplicationFactory that replaces SQL Server with SQLite in-memory
   and replaces IHoroscopeApiClient with a NSubstitute mock

2. Test cases:
   - Register: valid data → 201; duplicate email → 409; duplicate username → 409
   - Login: valid credentials → 200 + token; wrong password → 401
   - Dashboard (authenticated): returns 200 with zodiac + horoscope + days
   - Dashboard (unauthenticated): returns 401
   - Profile GET: returns user data
   - Profile PUT: updates email, does NOT update username even if sent
   - Horoscope cache: second identical dashboard request does NOT call IHoroscopeApiClient again

Commit: "test: integration tests"
```

---

## Phase 6 — Angular 21 Scaffold

**Goal**: Create the Angular 21 standalone zoneless app with routing and auth infrastructure.

**Prompt**:
```
Read docs/spec.md §10 (Angular Frontend) and CLAUDE.md.

Scaffold the Angular 21 frontend in frontend/horoscopo-web/:

1. Create with Angular CLI:
   ng new horoscopo-web --standalone --routing --style=scss --ssr=false
   Add Angular Material: ng add @angular/material (choose a theme)
   Enable zoneless in app.config.ts: provideExperimentalZonelessChangeDetection()
   Remove zone.js from angular.json polyfills

2. Folder structure:
   src/app/
     core/
       auth/           → AuthService, authGuard, authInterceptor
       models/         → UserDto, TokenDto, DashboardDto interfaces
       services/       → DashboardService, ProfileService
     features/
       auth/register/  → RegisterComponent
       auth/login/     → LoginComponent
       dashboard/      → DashboardComponent
       profile/        → ProfileComponent
     shared/           → reusable components if any

3. Routing (app.routes.ts):
   /             → redirect to /dashboard
   /auth/login   → LoginComponent (canActivate: unauthGuard)
   /auth/register → RegisterComponent (canActivate: unauthGuard)
   /dashboard    → DashboardComponent (canActivate: authGuard)
   /profile      → ProfileComponent (canActivate: authGuard)

4. AuthService (signal-based):
   - currentUser = signal<UserDto | null>(null)
   - isAuthenticated = computed(() => currentUser() !== null)
   - login(), register(), logout() methods
   - JWT stored in localStorage, loaded on init

5. authInterceptor (functional): adds Bearer token header
6. authGuard (functional): redirects to /auth/login if not authenticated
7. Environment files with apiUrl pointing to http://localhost:5000

Commit: "feat: angular scaffold — routing, auth infrastructure, services"
```

---

## Phase 7 — Auth Pages (Register + Login)

**Goal**: Register and Login pages with Angular Material forms and validation.

**Prompt**:
```
Read docs/spec.md §6 (DTOs) and §10 (Angular Frontend).

Implement auth pages in frontend/horoscopo-web/:

1. RegisterComponent:
   - Reactive form: username, email, birthDate (date picker), password, confirmPassword
   - Client-side validation: required, email format, password min 8 chars, passwords match
   - On success: redirect to /dashboard
   - On 409: show "Email or username already taken"
   - Use Angular Material: MatFormField, MatInput, MatDatepicker, MatButton

2. LoginComponent:
   - Reactive form: email, password
   - On success: redirect to /dashboard
   - On 401: show "Invalid credentials"

3. Shared layout: mat-card centered, app name in toolbar

4. Error handling: generic error snackbar for unexpected errors (MatSnackBar)

Commit: "feat: auth pages — register and login with Angular Material"
```

---

## Phase 8 — Dashboard Page

**Goal**: Dashboard showing horoscope, zodiac sign, and days until birthday.

**Prompt**:
```
Read docs/spec.md §6 (DashboardDto) and §10 (Angular Frontend).

Implement DashboardComponent in frontend/horoscopo-web/src/app/features/dashboard/:

1. On init: call DashboardService.getDashboard() using the inject() function
2. Display with Angular Material cards:
   - Card 1: Greeting "Welcome, {username}" + today's date
   - Card 2: Zodiac Sign — sign name + emoji icon (map sign → emoji in component, NOT from API icon field)
   - Card 3: Days until birthday — number + message ("X days until your birthday!")
            Special case: if today IS the birthday → "Happy Birthday! 🎉"
   - Card 4: Horoscope text
3. Loading state: MatProgressSpinner while fetching
4. Error state: MatCard with error message + retry button
5. Navbar: app name + "Profile" link + "Logout" button

Use signals: dashboardData = signal<DashboardDto | null>(null), isLoading = signal(true)

Commit: "feat: dashboard page with zodiac, horoscope, and birthday countdown"
```

---

## Phase 9 — Profile Page

**Goal**: Profile view and edit page.

**Prompt**:
```
Read docs/spec.md §6 (UpdateProfileRequest) and §10 (Angular Frontend).

Implement ProfileComponent in frontend/horoscopo-web/src/app/features/profile/:

1. On init: load profile from ProfileService.getProfile()
2. Display mode: show all fields (username shown as read-only, styled differently)
3. Edit mode: form with email, birthDate, optional password change (currentPassword + newPassword)
   - Username field: display-only, visually disabled, tooltip "Username cannot be changed"
   - Submit calls ProfileService.updateProfile() — does NOT send username in payload
4. On success: MatSnackBar "Profile updated successfully"
5. On error: show error under the relevant field

Commit: "feat: profile page — view and edit (username immutable)"
```

---

## Phase 10 — Polish + README

**Goal**: Final touches, error handling review, README with setup instructions.

**Prompt**:
```
Review the complete application and add final polish:

1. README.md (root): 
   - Project description
   - Prerequisites: .NET 10 SDK, Node.js 22+, SQL Server LocalDB
   - Setup steps (clone, migrate DB, run backend, run frontend)
   - Environment variables / appsettings explanation
   - Architecture overview diagram (ASCII)
   - API endpoints table

2. Backend:
   - Verify all endpoints return consistent ProblemDetails on errors
   - Add XML doc comments to all public controller methods (for Swagger)
   - Verify CORS is configured correctly

3. Frontend:
   - Add a 404 page for unknown routes
   - Verify JWT expiry handling: if token expired, auto-logout and redirect to login
   - Add favicon and update <title> to "Horoscopo App"

4. Git: verify .gitignore covers bin/, obj/, node_modules/, *.user, appsettings.Development.json

Commit: "chore: polish, README, error handling review"
```

---

## Checklist before delivery

- [ ] `dotnet build` — zero warnings (TreatWarningsAsErrors=true)
- [ ] `dotnet test` — all tests green
- [ ] `ng build --configuration production` — zero errors
- [ ] `dotnet ef database update` runs cleanly from scratch
- [ ] All 5 API endpoints work in Swagger
- [ ] Cache: second dashboard request for same user does NOT call external API
- [ ] Username update: PUT /api/profile ignores username field even if sent
- [ ] JWT expiry: 401 after 1 hour (or test with shorter expiry)
- [ ] README: another dev can clone + run with just the README instructions

---

## Token / context saving tips

| Tip | When |
|-----|------|
| `/clear` between phases | Always — each phase is independent |
| Reference `docs/spec.md §N` in prompts | Instead of re-explaining requirements |
| Do NOT paste the whole spec | Let Claude read the file with the Read tool |
| Use `Explore` agent for codebase search | When unsure where something is |
| Commit before each phase | So you can always rollback |
