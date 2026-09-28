# BankFlow Sentinel AI

An educational banking platform demonstrating Clean Architecture, reliable payment
workflows, and controlled AI integration in ASP.NET Core.

> ⚠️ **Simulated data only.** No real financial institutions, accounts, or transactions
> are involved. This project exists to demonstrate software engineering practices.

## Tech Stack
- .NET 10 / ASP.NET Core Web API (MVC controllers)
- Entity Framework Core + SQL Server
- xUnit (unit + integration tests)
- Ollama (local LLM) for AI-assisted features — added in a later phase

## Architecture

Modular monolith following Clean Architecture layering:

- `BankFlow.Domain` — entities, value objects, domain rules. No dependencies.
- `BankFlow.Application` — use cases, interfaces (ports), DTOs, validation. Depends on Domain only.
- `BankFlow.Infrastructure` — EF Core, SQL Server, AI provider adapters. Implements Application's interfaces.
- `BankFlow.Api` — HTTP endpoints (MVC controllers), authentication, DI composition root.

Each project is internally organized by **feature module** (`Accounts/`, `Payments/`,
`Fraud/`, `Audit/`, `Ai/`) rather than by technical type, so a feature's logic stays
together across layers and can be understood — or later extracted — as a unit.

## AI Safety Principles
- The AI model never has direct database access and never executes financial state
  changes. All model output is treated as untrusted input to deterministic,
  auditable application logic.

## Getting Started
See setup instructions below (added as the project grows).

## Project Status
🚧 Under active development — built step by step. See commit history / CHANGELOG.