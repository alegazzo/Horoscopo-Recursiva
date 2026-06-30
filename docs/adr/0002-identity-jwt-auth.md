# ADR 0002 — ASP.NET Core Identity + JWT Bearer

**Status**: Accepted  
**Date**: 2026-06-29

## Context

The PDF says: "puede usar las funcionalidades del sistema mediante un login desde una API de autenticación." This means authentication is required to access the dashboard and profile. We need to decide the auth mechanism.

## Decision

Use ASP.NET Core Identity for user management (password hashing, user store) combined with JWT Bearer tokens for stateless API authentication.

No refresh tokens in scope — the 1-hour JWT expiry is acceptable for a challenge.

## Rationale

- **Identity**: industry standard for .NET user management. Handles PBKDF2 password hashing, email normalization, concurrency stamps. No point reinventing.
- **JWT**: stateless, fits Angular SPA perfectly (stored in localStorage, sent as Bearer header). The challenge doesn't mention session state.
- **Extended AppUser**: `IdentityUser<Guid>` extended with `BirthDate` and `ZodiacSign` properties. Keeps user data in one table with Identity columns.

## Interpretation of "API de autenticación"

The PDF says "login desde una API de autenticación" — interpreted as: your own backend exposes a `/api/auth/login` endpoint (not a third-party OAuth provider). There is no instruction to use an external identity service like Auth0 or Azure AD B2C.

## Trade-offs

- Storing JWT in localStorage is vulnerable to XSS — httpOnly cookies would be more secure. Acceptable for this challenge scope; mention this in the interview as a production hardening point.
- No refresh token means user must re-login after 1 hour. Acceptable for the challenge.

## Consequences

- `AppUser` lives in Infrastructure, mapped to domain `User` in the repository implementation
- Domain `User` entity does NOT inherit from IdentityUser — clean separation maintained
- `IAuthService` abstraction in Application layer means domain tests don't depend on Identity
