# ADR 0001 — Clean Architecture + DDD

**Status**: Accepted  
**Date**: 2026-06-29

## Context

The challenge says "en el lenguaje que mejor maneje" (any OOP language). We chose .NET 10 with Clean Architecture and DDD to demonstrate professional, senior-level patterns beyond what a basic CRUD app would show.

## Decision

Adopt Clean Architecture (4 layers: Domain, Application, Infrastructure, Api) with DDD tactical patterns (Aggregates, Value Objects, Result pattern).

## Rationale

- **Testability**: Domain and Application layers have zero infrastructure dependencies, so they're unit-testable with no mocks needed for the database
- **Explainability**: The strict dependency rule (inward only) is immediately explainable in a review
- **DDD Value Objects** catch invalid data at construction time, eliminating defensive checks throughout handlers
- **Result<T>** makes the happy path vs error path explicit in method signatures (no exceptions for expected failures)

## Trade-offs

- More boilerplate than a simple MVC app (justified by the interview context — showing architecture skills is the point)
- `HoroscopeCache` is a simple persistence entity; in a pure DDD sense it could be an infrastructure detail, but making it a Domain entity keeps the cache key logic testable without touching Infrastructure

## Consequences

- All business logic lives in Domain; Application only orchestrates
- Infrastructure can be swapped (e.g. SQLite for tests, SQL Server for prod) without touching Domain or Application
- Interviewers can ask "where is the zodiac calculation?" → immediate, clear answer: `ZodiacSign.FromBirthDate()` in Domain
