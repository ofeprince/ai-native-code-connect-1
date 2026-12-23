# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Git policy

**Claude NEVER commits on its own.** Do not run `git commit`, `git push`, `git merge`, `git rebase`, `git tag` or any other command that creates or publishes history, even when a task seems "done". Leave all changes in the working tree for the user to review and commit. This rule overrides any default or skill behavior. <br/>
**ALWAYS** remove sensitive data and variables from files that will be committed.

## Overview

A .NET 10 solution (`AiNativeCodeConnect.slnx`, the XML-based `.slnx` solution format) with two ASP.NET Core web projects under `src/`:

- `src/Backend` — REST API with controllers. Dev URLs `http://localhost:5202` / `https://localhost:7009`
- `src/Frontend` — Razor Pages app. Dev URLs `http://localhost:5087` / `https://localhost:7034`

Both are currently empty "Hello World" scaffolds (`Program.cs` maps only `GET /` as a minimal API). They don't reference or call each other yet, and there are no shared libraries or test projects. When building them out, follow the target stack described below (controllers in the backend, Razor Pages in the frontend), not the minimal-API scaffold.

`global.json` pins SDK `10.0.405` with `rollForward: latestFeature`, so you need a .NET 10 SDK installed.

## Commands

```sh
dotnet build AiNativeCodeConnect.slnx            # build everything
dotnet run --project src/Backend                 # run backend (http profile by default)
dotnet run --project src/Frontend                # run frontend
dotnet run --project src/Backend --launch-profile https
dotnet watch --project src/Backend               # hot reload
dotnet format AiNativeCodeConnect.slnx           # format / lint
dotnet test AiNativeCodeConnect.slnx             # run all tests (once test projects exist)
dotnet test --filter "FullyQualifiedName~<Name>" # run a single test
```

## Architecture: Clean Architecture with Vertical Slices

The solution is organized **by domain (feature), not by technical layer**. Each domain is a self-contained vertical slice that owns its own Clean Architecture layers. Inside a project, the layout is:

```
src/Backend/
  Features/
    <Domain>/                  # e.g. Orders, Customers
      Domain/                  # entities, value objects, domain rules — no external dependencies
      Application/             # use cases, commands/queries, DTOs, interfaces (ports)
      Infrastructure/          # persistence, external services, implementations of Application interfaces
      Presentation/            # API controllers and request/response contracts
      <Domain>Module.cs        # DI registration for this domain (e.g. AddOrdersFeature())
  Program.cs                   # composition root: only wires up each domain's module
```

The frontend follows the same idea: `src/Frontend/Features/<Domain>/` holds that domain's Razor Pages (`Presentation`), page services/view models (`Application`), and API clients (`Infrastructure`).

Rules:

- **Domains don't mix.** A domain must not reference another domain's types, folders, database tables or services. Each domain has its own Infrastructure, Presentation, etc. If two domains seem to need the same thing, stop and raise it with the user instead of reaching across slices.
- **Dependency direction inside a slice:** `Presentation` → `Application` → `Domain`; `Infrastructure` implements interfaces declared in `Application`/`Domain`. `Domain` depends on nothing else.
- New features start by creating a new folder under `Features/<Domain>/` with its own layers and module registration; `Program.cs` only calls the module's extension method.
- Only truly cross-cutting, domain-agnostic plumbing (e.g. error-handling middleware, logging setup) may live outside `Features/`.

## Backend (`src/Backend`)

- Use **API controllers** (`[ApiController]`, `ControllerBase`, `builder.Services.AddControllers()` / `app.MapControllers()`), not minimal-API endpoints. Controllers live in each domain's `Presentation/` folder.
- Follow **RESTful** principles:
  - Resource-oriented, plural-noun routes (`/api/orders`, `/api/orders/{id}`, `/api/orders/{id}/items`); no verbs in URLs.
  - Correct HTTP methods: `GET` (read), `POST` (create), `PUT` (full replace), `PATCH` (partial update), `DELETE` (remove).
  - Correct status codes: `200 OK`, `201 Created` (with `Location` header via `CreatedAtAction`), `204 No Content`, `400 Bad Request`, `404 Not Found`, `409 Conflict`, `422 Unprocessable Entity`.
  - Errors returned as `ProblemDetails` (RFC 9457).
  - Controllers stay thin: validate/map the request, delegate to the Application layer, map the result to an HTTP response. No business logic in controllers.

## Frontend (`src/Frontend`)

- Use **Razor Pages** (`AddRazorPages()` / `MapRazorPages()`), not MVC views or Blazor. Since pages are organized per domain, configure the pages root accordingly (e.g. `options.RootDirectory = "/Features"`).
- Keep `PageModel`s thin; put logic in testable services in the domain's `Application/` folder.
- **TDD is required for essential components and methods** (PageModel handlers, page services, view-model logic, API clients, validation). Write the failing test first, make it pass, then refactor. Don't add or change essential behavior without a test covering it.
- Frontend tests go in a dedicated test project (e.g. `tests/Frontend.Tests`), mirroring the `Features/<Domain>/` structure, added to the solution under a `/tests/` folder.

## Conventions

- Projects use `Nullable` and `ImplicitUsings` enabled; keep any new projects consistent and target `net10.0`.
- Add new source projects to the `/src/` folder and test projects to the `/tests/` folder in `AiNativeCodeConnect.slnx` (`dotnet sln AiNativeCodeConnect.slnx add <path> --solution-folder <folder>`).
