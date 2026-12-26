# Ledger

**A double-entry bookkeeping & personal-finance platform — built in C# / .NET 8, where the books literally cannot go out of balance.**

Ledger is a real accounting engine, not a list of transactions with a running total. Every transaction is a **journal entry** made of **postings** that must balance (total debits = total credits), and that invariant is enforced in the domain layer — an unbalanced entry simply cannot be constructed. Account balances are never stored; they are **derived** by summing immutable postings, so the trial balance always balances and the balance sheet always satisfies the accounting equation **Assets = Liabilities + Equity**.

It's a polyglot-of-one-language, service-oriented solution: an **ASP.NET Core** minimal API over **EF Core (SQLite)**, a pure **domain library**, and a **Blazor WebAssembly** SPA — C# from the database to the browser.

---

## Why this project exists

Most "finance tracker" projects store a balance column and add/subtract from it — which drifts the moment anything goes wrong. Ledger is deliberately built the way real accounting systems are:

- **The invariant is the point.** `JournalEntry` validates in its constructor that debits equal credits and that every posting is a debit *xor* a credit. `DoubleEntryException` is thrown otherwise. There is no code path that persists an unbalanced entry — the API surfaces the same rule as a `400`.
- **Balances are derived, never stored.** `Reports` sums postings on demand to produce account balances, the trial balance, the income statement and the balance sheet. Because they're pure functions of the journal, the reports are internally consistent by construction (net income from the income statement equals the retained earnings on the balance sheet).
- **A pure, tested core.** The whole domain (`Ledger.Domain`) has no framework dependencies and is covered by xUnit tests; the API is covered by integration tests that drive it over HTTP against a throwaway database.

This mirrors the "rigorous core, graceful shell" approach: the interesting correctness lives in a small, pure, well-tested place.

## Tech stack

| Layer | Choice |
|---|---|
| **Language** | C# 12 / .NET 8 — end to end, API to browser |
| **API** | ASP.NET Core minimal APIs, JWT auth (HS256), BCrypt password hashing |
| **Domain** | Dependency-free `Ledger.Domain` — entities with enforced invariants + pure report calculators |
| **Persistence** | EF Core 8 over SQLite (zero external services to run) |
| **Frontend** | Blazor WebAssembly SPA, custom CSS design system, light/dark |
| **Shared** | `Ledger.Shared` DTOs referenced by both API and client |
| **Testing** | xUnit + FluentAssertions — domain unit tests + `WebApplicationFactory` API integration tests |
| **Infra** | GitHub Actions CI (restore → build → test) |

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        SPA["Blazor WebAssembly SPA<br/>(dashboard, journal, reports)"]
    end
    subgraph API["ASP.NET Core API"]
        AUTH["JWT auth endpoints"]
        REST["accounts / entries / reports"]
    end
    DOM["Ledger.Domain<br/>(double-entry invariant +<br/>pure report calculators)"]
    DB[("SQLite via EF Core")]

    SPA <-->|"JSON + Bearer JWT"| AUTH
    SPA <-->|"typed DTOs (Ledger.Shared)"| REST
    REST --> DOM
    REST --> DB
    DOM -. "same code runs in unit tests" .- REST
```

The domain library is the single source of accounting truth: the API constructs domain objects (which validate themselves) and runs the domain's report calculators, and the unit tests exercise those exact functions.

## Features

- **Chart of accounts** across the five classifications (Asset, Liability, Equity, Income, Expense) with correct normal-balance sign handling.
- **Journal** with a builder that shows a **live balance check** — you can't post until debits equal credits.
- **Dashboard**: net worth, assets/liabilities, income vs. expenses this month, largest balances.
- **Reports**: Trial Balance (with a balanced/unbalanced indicator), Income Statement, Balance Sheet (with the A = L + E check).
- **Auth & isolation**: JWT sessions; every account and entry is scoped to its owner at the data layer.
- **Seeded demo**: a demo user with a realistic chart of accounts and a few months of balanced activity.

## Getting started

Requires the **.NET 8 SDK**. No database server needed — SQLite is a file, created and seeded on first run.

**API** (terminal 1):

```bash
cd src/Ledger.Api
dotnet run
# → http://localhost:5280  (Swagger at /swagger). Creates + seeds ledger.db on boot.
```

**Client** (terminal 2):

```bash
cd src/Ledger.Client
dotnet run
# → opens the Blazor SPA; it talks to the API at http://localhost:5280
```

**Demo login:** `demo@ledger.dev` / `password123`

## Testing

```bash
dotnet test
```

- **Domain unit tests** (`Ledger.Tests/DomainTests.cs`): posting/entry invariants, normal-balance signs, and a complete set of books whose trial balance balances, income statement nets correctly, and balance sheet satisfies A = L + E.
- **API integration tests** (`Ledger.Tests/ApiTests.cs`): boot the real API against a throwaway SQLite file via `WebApplicationFactory`, then signup → create accounts → post a balanced entry → assert the reports reconcile, and assert an unbalanced entry is rejected with `400`.

## Project layout

```
ledger/
├── src/
│   ├── Ledger.Domain/   # pure: AccountType, Posting, JournalEntry (invariant), Reports (calculators)
│   ├── Ledger.Shared/   # DTOs shared by API + client
│   ├── Ledger.Api/      # ASP.NET Core: EF Core context, JWT auth, endpoints, seed
│   └── Ledger.Client/   # Blazor WebAssembly SPA
├── tests/
│   └── Ledger.Tests/    # xUnit: domain unit tests + API integration tests
└── .github/workflows/   # CI
```

## License

MIT — see [LICENSE](LICENSE).
