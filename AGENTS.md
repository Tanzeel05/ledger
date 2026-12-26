# AGENTS.md — Ledger

A .NET 8 solution: a double-entry bookkeeping engine with an ASP.NET Core API and a Blazor WebAssembly SPA.

## Projects
- `src/Ledger.Domain` — **pure, no framework deps.** The accounting core: `AccountType` (normal-balance rules), `Posting`, `JournalEntry` (enforces debits = credits in its constructor), and `Reports` (trial balance / income statement / balance sheet calculators). This is the single source of accounting truth — change behaviour here, and it's covered by unit tests.
- `src/Ledger.Shared` — DTOs on the wire, referenced by both API and client.
- `src/Ledger.Api` — ASP.NET Core minimal APIs, EF Core (SQLite), JWT auth, demo seed. Endpoints live in `Endpoints/`; domain→DTO mapping in `Mapping.cs`.
- `src/Ledger.Client` — Blazor WASM SPA (auth via JWT in local storage + `AuthenticationStateProvider`).
- `tests/Ledger.Tests` — xUnit: domain unit tests + `WebApplicationFactory` API integration tests.

## Conventions
- Never store a balance. Balances/reports are always derived from postings via `Reports`.
- Construct domain objects through their validating constructors; catch `DoubleEntryException` at the API edge and return `400`.
- Every account/entry query is scoped to the authenticated user (`ClaimsPrincipal.RequireUserId()`).
- Money is always `decimal`, rounded to cents via `Money.Round` — never `double`.

## Commands
- `dotnet build` / `dotnet test` (from repo root).
- Run API: `dotnet run --project src/Ledger.Api` (→ http://localhost:5280, seeds `ledger.db`).
- Run client: `dotnet run --project src/Ledger.Client`.
- Schema: `db.Database.EnsureCreated()` on startup (SQLite). Demo: `demo@ledger.dev` / `password123`.

## Gotchas
- Port 8000 is blocked on this Windows box; the API is pinned to 5280 (launchSettings + `UseUrls`).
- The client needs `Microsoft.Extensions.Http` (for `AddHttpClient`) and `Microsoft.AspNetCore.Components.Authorization`.
