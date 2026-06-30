# ADR 0003 — Horoscope API Caching Strategy

**Status**: Accepted  
**Date**: 2026-06-29

## Context

The PDF explicitly requires: "minimizar las llamadas a la API de horóscopo cuando una misma solicitud va a generar el mismo resultado."

The horoscope for a given sign+date+lang is deterministic: the same sign on the same day will always return the same text. There is no need to call the external API more than once per (sign, date, lang) combination.

## Decision

Two-level cache:
1. **IMemoryCache** — in-process, fastest, expires at midnight of the cached day
2. **HoroscopeCache DB table** — persists across app restarts, unique constraint on (Sign, Date, Lang)

## Cache Key

`"horoscope:{sign}:{date:yyyy-MM-dd}:{lang}"`

Example: `"horoscope:aries:2026-06-29:es"`

## Flow

```
Request arrives for (sign, date, lang)
  ↓
Check IMemoryCache
  → HIT → return text (no DB, no HTTP call)
  → MISS ↓
Check HoroscopeCache table in DB
  → HIT → add to IMemoryCache, return text
  → MISS ↓
Call external API (https://newastro.vercel.app)
  → OK → save to DB table, add to IMemoryCache, return text
  → FAIL → return Result.Failure (surface error to user)
```

## Rationale

- IMemoryCache alone would lose all cached data on restart — acceptable for a toy app, but the DB layer shows production thinking
- Redis would be the next step for a distributed deployment, but adds infrastructure complexity outside the challenge scope
- The unique DB constraint prevents duplicate inserts under concurrent requests (instead of a race condition writing duplicate rows)

## TTL

IMemoryCache entries expire at the end of the calendar day (midnight local time or UTC consistently). The DB has no TTL — old entries accumulate but are negligible in size. A production system would add a cleanup job; out of scope here.

## Consequences

- `HoroscopeService` (Infrastructure) is the cache-aware orchestrator
- `IHoroscopeApiClient` is the pure HTTP client — single responsibility, easily mocked in tests
- In integration tests, `IHoroscopeApiClient` is replaced with a NSubstitute mock and we can verify it's called exactly once for repeated requests
