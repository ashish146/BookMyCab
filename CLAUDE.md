# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Run the application
cd BookMyCab.Web && dotnet run

# Build the solution
dotnet build BookMyCab.slnx

# Apply EF Core migrations
dotnet ef database update --project BookMyCab.Infrastructure --startup-project BookMyCab.Web

# Add a new migration
dotnet ef migrations add <MigrationName> --project BookMyCab.Infrastructure --startup-project BookMyCab.Web

# Remove last migration (only if not applied)
dotnet ef migrations remove --project BookMyCab.Infrastructure --startup-project BookMyCab.Web
```

There are no automated tests. Manual test scenarios are described in README.md.

## Architecture

Clean 4-layer architecture with strict dependency flow:

```
BookMyCab.Web (MVC Controllers, Views, ViewModels)
    ↓
BookMyCab.Application (Services, Interfaces, AutoMapper Profiles)
    ↓
BookMyCab.Infrastructure (EF Core DbContext, Repositories, Migrations, SeedData)
    ↓
BookMyCab.Domain (Entities, Enums)
```

**Domain** has zero external dependencies. **Infrastructure** depends on Domain. **Application** depends on Domain and defines interfaces that Infrastructure implements. **Web** depends on Application and Infrastructure.

### Key Patterns

- **Repository + Unit of Work:** `Repository<T>` (generic) in Infrastructure. `UnitOfWork` aggregates all typed repos and is injected into services. Services call `await _unitOfWork.SaveChangesAsync()` to commit.
- **Service Layer:** All business logic lives in Application/Services. Controllers are thin — they call one service method and return a view or redirect.
- **Role-Based Auth:** Cookie authentication with claims. Three roles: `Admin`, `Driver`, `Customer`. Controllers use `[Authorize(Roles = "...")]`. Admin area has a separate route: `Admin/{controller=Dashboard}/{action=Index}/{id?}`.
- **TempData** is the standard pattern for flash messages across redirects (`TempData["Success"]`, `TempData["Error"]`).
- **AutoValidateAntiforgeryToken** is applied globally — no need to add `[ValidateAntiForgeryToken]` manually on individual POSTs.

### EF Core Configuration

Entity mappings use Fluent API in `BookMyCab.Infrastructure/Configurations/`. There are no data annotations on entities. Always add a corresponding `*Configuration.cs` file when adding a new entity, and register it with `modelBuilder.ApplyConfigurationsFromAssembly(...)` (already wired in `BookMyCabDbContext`).

### Database Seeding

`SeedData.SeedAsync()` runs on startup via `db.Database.Migrate()` in `Program.cs`. It is idempotent (checks for existing data before inserting). Default SQL Server connection targets `Server=DEV` with `sa` / `Admin@1234`. Change this via User Secrets for local development.

**Seeded test credentials:**
- Admin: `admin@bookmycab.com` / `Admin@1234`
- Drivers: `rahul@driver.com`, `amit@driver.com`, `suresh@driver.com` / `Driver@123`
- Customer: `priya@example.com` / `Driver@123`

### Frontend

All frontend libraries are loaded via CDN (Bootstrap 5.3, jQuery 3.7, Leaflet, Chart.js, DataTables, SweetAlert2, Toastr). Custom JS is in `wwwroot/js/` — `booking.js` handles the Leaflet map, Nominatim geocoding, Haversine distance calculation, and fare estimation AJAX calls. Fare estimation is done server-side at `BookingController.EstimateFare`.

Two layouts: `_Layout.cshtml` (customer/public), `_AdminLayout.cshtml` (admin area). `_LoginLayout.cshtml` is a minimal layout for auth pages.

### PDF Generation

`PdfService` uses **QuestPDF** (Community license) to generate booking invoices. Invoked from `BookingController.Invoice`.

### File Uploads

Profile photos land in `wwwroot/uploads/profiles/`. The stored path is relative (e.g., `/uploads/profiles/filename.jpg`) and used directly in `<img src="...">` tags.

### Logging

Serilog writes rolling daily log files to `wwwroot/logs/bookmycab-.log`. Log level defaults to `Information`; Microsoft/System namespaces are set to `Warning`.

<!-- code-review-graph MCP tools -->
## MCP Tools: code-review-graph

**IMPORTANT: This project has a knowledge graph. ALWAYS use the
code-review-graph MCP tools BEFORE using Grep/Glob/Read to explore
the codebase.** The graph is faster, cheaper (fewer tokens), and gives
you structural context (callers, dependents, test coverage) that file
scanning cannot.

### When to use graph tools FIRST

- **Exploring code**: `semantic_search_nodes` or `query_graph` instead of Grep
- **Understanding impact**: `get_impact_radius` instead of manually tracing imports
- **Code review**: `detect_changes` + `get_review_context` instead of reading entire files
- **Finding relationships**: `query_graph` with callers_of/callees_of/imports_of/tests_for
- **Architecture questions**: `get_architecture_overview` + `list_communities`

Fall back to Grep/Glob/Read **only** when the graph doesn't cover what you need.

### Key Tools

| Tool | Use when |
|------|----------|
| `detect_changes` | Reviewing code changes — gives risk-scored analysis |
| `get_review_context` | Need source snippets for review — token-efficient |
| `get_impact_radius` | Understanding blast radius of a change |
| `get_affected_flows` | Finding which execution paths are impacted |
| `query_graph` | Tracing callers, callees, imports, tests, dependencies |
| `semantic_search_nodes` | Finding functions/classes by name or keyword |
| `get_architecture_overview` | Understanding high-level codebase structure |
| `refactor_tool` | Planning renames, finding dead code |

### Workflow

1. The graph auto-updates on file changes (via hooks).
2. Use `detect_changes` for code review.
3. Use `get_affected_flows` to understand impact.
4. Use `query_graph` pattern="tests_for" to check coverage.
