# A2 — Web API

## Project Context

.NET 10 REST API, currently a single project at the repo root (`A2.csproj` / `A2.slnx`). Still has the default template scaffold (`WeatherForecastController`) — replace it when the first real feature is built.

**Architecture: Vertical Slice Architecture (VSA)**
Chosen for a solo developer with moderate domain complexity — VSA keeps each feature self-contained and avoids the overhead of enforcing layer boundaries (Clean Architecture / DDD) that only pays off with larger teams or a genuinely rich domain model.

## Tech Stack

- **.NET 10** / C# 14
- **ASP.NET Core Minimal APIs** — target state is `IEndpointGroup` per feature with `app.MapEndpoints()` auto-discovery. The project currently uses MVC controllers (`AddControllers()` / `MapControllers()`); migrate feature-by-feature to minimal API endpoints rather than a big-bang rewrite.
- **Entity Framework Core** with **PostgreSQL** (`Npgsql.EntityFrameworkCore.PostgreSQL`) — not yet wired up
- **JWT bearer auth** — not yet wired up
- **Mediator** (source-generated, MIT) or raw handlers — command/query dispatch
- **FluentValidation** — request validation
- **Serilog** — structured logging
- **xUnit v3** + **Testcontainers** — testing (no test project yet)

## Architecture — Vertical Slice

```
A2/
  Features/
    [Feature]/
      [Operation].cs          # Command/Query + Handler + Response
  Common/
    Behaviors/                # Mediator pipeline behaviors
    Persistence/               # DbContext, EF configurations
    Extensions/                 # Service registration helpers
  Program.cs
```

```
tests/
  A2.Tests/
    Features/
      [Feature]/
        [Operation]Tests.cs
    Fixtures/
      ApiFixture.cs             # WebApplicationFactory + Testcontainers
```

## Coding Standards

- **C# 14 features** — Use primary constructors, collection expressions, `field` keyword, records, pattern matching
- **File-scoped namespaces** — Always
- **`var` for obvious types** — Use explicit types when the type isn't clear from context
- **Naming** — PascalCase for public members, `_camelCase` for private fields, suffix async methods with `Async`
- **No regions** — Ever
- **No comments for obvious code** — Only comment "why", never "what"

## Skills

Load these dotnet-claude-kit skills for context:

- `modern-csharp` — C# 14 language features and idioms
- `vertical-slice` — Feature folder structure and handler patterns
- `minimal-api` — Endpoint routing, TypedResults, OpenAPI metadata (for migrating off controllers)
- `ef-core` — DbContext patterns, query optimization, migrations
- `authentication` — JWT setup
- `testing` — xUnit v3, WebApplicationFactory, Testcontainers
- `error-handling` — Result pattern, ProblemDetails
- `logging` — Serilog, OpenTelemetry
- `configuration` — Options pattern, secrets management
- `dependency-injection` — Service registration patterns
- `workflow-mastery` — Parallel worktrees, verification loops, subagent patterns, context discipline
- `instinct-system` — Capture corrections, instincts, and discoveries as persistent learning

## MCP Tools

> **Setup:** Install once globally with `dotnet tool install -g CWM.RoslynNavigator` and register with `claude mcp add --scope user cwm-roslyn-navigator -- cwm-roslyn-navigator --solution ${workspaceFolder}`. After that, these tools are available in every .NET project.

Use `cwm-roslyn-navigator` tools to minimize token consumption:

- **Before modifying a type** — Use `find_symbol` to locate it, `get_public_api` to understand its surface
- **Before adding a reference** — Use `find_references` to understand existing usage
- **To understand architecture** — Use `get_project_graph` to see project dependencies
- **To find implementations** — Use `find_implementations` instead of grep for interface/abstract class implementations
- **To check for errors** — Use `get_diagnostics` after changes

## Commands

```bash
# Build
dotnet build

# Run (development)
dotnet run

# Run tests
dotnet test

# Add EF migration
dotnet ef migrations add [Name]

# Apply migrations
dotnet ef database update

# Format check
dotnet format --verify-no-changes
```

## Workflow

- **Plan first** — Enter plan mode for any non-trivial task (3+ steps or architecture decisions). Iterate until the plan is solid before writing code.
- **Verify before done** — Run `dotnet build` and `dotnet test` after changes. Use `get_diagnostics` via MCP to catch warnings. Ask: "Would a staff engineer approve this?"
- **Fix bugs autonomously** — When given a bug report, investigate and fix it without hand-holding. Check logs, errors, failing tests — then resolve them.
- **Stop and re-plan** — If implementation goes sideways, STOP and re-plan. Don't push through a broken approach.
- **Learn from corrections** — After any correction, capture the pattern in memory so the same mistake never recurs.

## Anti-patterns

Do NOT generate code that:

- Defines endpoints in Program.cs — use `IEndpointGroup` per feature with `app.MapEndpoints()` auto-discovery
- Manually wires MapGroup calls in Program.cs — Program.cs should never change when adding endpoints
- Uses `DateTime.Now` — use `TimeProvider` injection instead
- Creates `new HttpClient()` — use `IHttpClientFactory`
- Uses `async void` — always return `Task`
- Blocks with `.Result` or `.Wait()` — await instead
- Uses `Results.Ok()` — use `TypedResults.Ok()` for OpenAPI
- Returns domain entities from endpoints — always map to response DTOs
- Creates repository abstractions over EF Core — use DbContext directly
- Uses in-memory database for tests — use Testcontainers
- Catches bare `Exception` — catch specific types, let the global handler catch the rest
- Uses string interpolation in log messages — use structured logging templates
</content>
