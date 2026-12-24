# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Git policy

**Claude NEVER commits on its own.** Do not run `git commit`, `git push`, `git merge`, `git rebase`, `git tag` or any other command that creates or publishes history, even when a task seems "done". Leave all changes in the working tree for the user to review and commit. This rule overrides any default or skill behavior. <br/>
**ALWAYS** remove sensitive data and variables from files that will be committed.

## Overview

A .NET 10 solution (`AiNativeCodeConnect.slnx`, the XML-based `.slnx` solution format) with two ASP.NET Core web projects under `src/`:

- `src/Backend` — REST API with controllers. Dev URLs `http://localhost:5202` / `https://localhost:7009`
- `src/Frontend` — Razor Pages app. Dev URLs `http://localhost:5087` / `https://localhost:7034`

The backend has the `Auth`, `Posts` and `Health` features; the frontend has `Auth` and `Posts` and calls the backend over HTTP (`Backend:BaseUrl`). Tests live in `tests/Backend.Tests` and `tests/Frontend.Tests`; there are no shared libraries, only the `Shared/` folder of each project (see Shared concepts). When extending them, follow the target stack described below (controllers in the backend, Razor Pages in the frontend), not the minimal-API scaffold.

`global.json` pins SDK `10.0.405` with `rollForward: latestFeature`, so you need a .NET 10 SDK installed.

## Commands

```sh
dotnet build AiNativeCodeConnect.slnx            # build everything
dotnet run --project src/Backend                 # run backend (http profile by default)
dotnet run --project src/Frontend                # run frontend
dotnet run --project src/Backend --launch-profile https
dotnet watch --project src/Backend               # hot reload
dotnet format AiNativeCodeConnect.slnx           # format / lint
dotnet test AiNativeCodeConnect.slnx             # run all tests (needs Docker running)
dotnet test --filter "FullyQualifiedName~<Name>" # run a single test
docker compose up -d --build --wait              # run the whole stack (needs .env, see .env.example)
docker compose up -d --wait postgres             # only the database, for dotnet run
npx lighthouse http://localhost:5087/login --view                  # audit a page (mobile)
npx lighthouse http://localhost:5087/login --view --preset=desktop # audit a page (desktop)
```

## Database and containers

- PostgreSQL, accessed with Dapper + Npgsql. Each domain owns its own schema (e.g. `auth`) and its own `ConnectionStrings:<Domain>`.
- The connection string is a secret: user-secrets or environment variables, never `appsettings*.json`. Docker Compose reads secrets from `.env`, which is never committed; document new variables in `.env.example` without values.
- A new domain database extends `Shared/Postgres/PostgresDatabase` and is registered with `AddDomainDatabase`, which also adds its initializer and health check.
- Tables are created at startup with idempotent SQL. There is no migration tool yet: changing an existing table requires introducing one first.
- Images are resized and re-encoded to WebP before being stored, in their own table (`STORAGE EXTERNAL`), so listing queries never read the bytes. They are served with an `ETag` and a versioned address.
- Sample data is created only when `Posts:Seed` is `true` (Development and `compose.override.yaml`). It never creates user accounts.
- Tests that touch the database use `TestDatabase.Create()` (Testcontainers), never a developer's or shared database.
- `docker compose down -v` deletes the database volume: never run it without asking the user.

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

- **Domains don't mix.** A domain must not reference another domain's types, folders, database tables or services. Each domain has its own Infrastructure, Presentation, etc. What two or more domains need goes to `Shared/` (see below), never reached across slices.
- **Dependency direction inside a slice:** `Presentation` → `Application` → `Domain`; `Infrastructure` implements interfaces declared in `Application`/`Domain`. `Domain` depends on nothing else.
- New features start by creating a new folder under `Features/<Domain>/` with its own layers and module registration; `Program.cs` only calls the module's extension method.
- Only truly cross-cutting plumbing (e.g. error-handling middleware, logging setup) and shared concepts may live outside `Features/`.

### Shared concepts (`Shared/<Concept>/`)

The goal is to never duplicate tables or entities across domains.

- A concept goes to `Shared/<Concept>/` only when two or more domains need it. Today: `Shared/Identity` (who is making the request), `Shared/Postgres` (database base class, initializer and health check) and, in the frontend, `Shared/` layouts, menu, icons and tag helpers.
- Each table or entity has exactly **one owner**. Users live only in `auth.users`; other domains keep the user id, plus the display name taken from the token when the record was created (no foreign key, no lookup, no authors table).
- `Features/` may depend on `Shared/`; `Shared/` never depends on a feature.
- Before creating a table or entity that resembles an existing one, stop and raise it with the user.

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
- `page` is reserved by Razor Pages: do not use it as a query parameter or handler argument.
- Keep `PageModel`s thin; put logic in testable services in the domain's `Application/` folder.
- **TDD is required for essential components and methods** (PageModel handlers, page services, view-model logic, API clients, validation). Write the failing test first, make it pass, then refactor. Don't add or change essential behavior without a test covering it.
- Frontend tests go in a dedicated test project (e.g. `tests/Frontend.Tests`), mirroring the `Features/<Domain>/` structure, added to the solution under a `/tests/` folder.

## Authentication and session

- The backend issues a JWT with `sub` and `name` only — never the email or other personal data, since anyone holding the token can read it. Endpoints read it through `UserIdentity.From(User)`.
- The frontend keeps a **server-side session** (`SessionTicketStore`, in memory) for signed in users. The cookie is `HttpOnly`, `SameSite=Lax` and carries only the session key; the token never reaches the browser. The session expires with the token, and logging out (`POST /logout`) removes it.
- Restarting the frontend signs everyone out; running more than one instance requires a distributed ticket store and persisted data protection keys.
- Calls to the backend get the token from `AccessTokenHandler` (`Shared/Identity`). A `401` ends the session.
- Visitors can read; anything that changes data requires login. `returnUrl` is followed only when local.

## Accessibility and Lighthouse (required)

Every page and component must conform to **WCAG 2.2 level AA** and score in Lighthouse, on mobile and desktop: **100 in Accessibility, Best Practices and SEO, and at least 90 in Performance**. This applies to error and failure states too, not only to the first load. A UI change that breaks this is not done.

Markup and behavior:
- Semantic HTML first (one `<main>`, one `<h1>`, real buttons, links, lists and labels); add ARIA only where HTML can't express it. Keep `lang="pt-BR"` and never disable zoom.
- Every input has a visible `<label>` and `autocomplete` when applicable. Say which fields are required and explain format rules *before* the user submits.
- Use the `.field`, `.hint` and `.error` classes of `site.css` for form fields, and `Shared/_AppLayout.cshtml` for screens with the menu.
- Bind form fields with `asp-for` and errors with `asp-validation-for`: the tag helpers in `src/Frontend/Shared/TagHelpers/` add `required`, `aria-invalid`, `aria-describedby` and focus on the first invalid field. Add hints with `aria-describedby` on the input.
- Announce failures with `role="alert"` and success with `role="status"`. Color is never the only cue.
- Everything works with the keyboard, in a logical order, with a visible focus indicator.
- Search and filters are a `GET` form applied by the backend only when submitted; never filter as the user types.
- Controls that need JavaScript start `hidden` and are revealed by the script (`wwwroot/js/app.js`).
- No `href="#"` or controls that do nothing. A feature that doesn't exist yet is plain text marked "(em breve)".
- Informative images have a descriptive `alt`; decorative ones have `alt=""` or `aria-hidden="true"`.

Layout and color:
- Contrast of at least 4.5:1 for text and 3:1 for large text, component boundaries and focus indicators.
- No horizontal scrolling at 320px wide, and nothing clipped at 200% zoom or with increased text spacing: prefer `min-height` over fixed heights and let text wrap.
- Pointer targets of at least 24x24px.

Performance and SEO:
- Each page sets `ViewData["Title"]` and `ViewData["Description"]`.
- Images are compressed (WebP or SVG) with `width`/`height` matching the file; the main above-the-fold image has `fetchpriority="high"`.
- Fonts and other assets are served from `wwwroot`, not from third-party hosts.
- The browser console stays free of errors.

Verification:
- Page tests (`tests/Frontend.Tests`) cover the accessible markup, written first as part of TDD.
- Before finishing a UI change, run Lighthouse on the affected pages and report the scores. Audit a published Release build in the `Production` environment so compression and caching are realistic.
- A Lighthouse 100 does not prove WCAG conformance (it only sees the initial state and a subset of criteria): also check by keyboard, at 320px, and with the form in its error states.

## Conventions

- Projects use `Nullable` and `ImplicitUsings` enabled; keep any new projects consistent and target `net10.0`.
- Add new source projects to the `/src/` folder and test projects to the `/tests/` folder in `AiNativeCodeConnect.slnx` (`dotnet sln AiNativeCodeConnect.slnx add <path> --solution-folder <folder>`).
