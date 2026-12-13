# Release Notes

## Unreleased

This release adds public API, so it is 11.1.0. Nothing in it breaks existing code.

### Dependencies: only what you use

CoreDesign packages should bring only the dependencies their users need. Today CoreDesign.Shared does not: a project that references only CoreDesign.Logging (which references Shared) restores 69 NuGet packages, including Aspire's hosting stack, gRPC and EF Core, none of which Logging uses. This release starts fixing that without breaking anything; CoreDesign 12.0, the .NET 12 release, completes it.

- **CoreDesign.Shared: `AddAppSettings` for any host.** A new overload on `IConfigurationManager` does what the builder overloads do, without needing a particular builder type. Aspire AppHost projects call `builder.Configuration.AddAppSettings(builder.Environment, builder.Services)`.
- **CoreDesign.Shared: `AddAppSettings(this IDistributedApplicationBuilder)` is obsolete.** It still works, with a compiler warning that names the replacement. It is the only reason Shared references Aspire, and it is removed in CoreDesign 12.
- **CoreDesign.Shared declares two packages it already used.** `Microsoft.Extensions.Configuration.EnvironmentVariables` and `.CommandLine` arrived only through Aspire; they are now explicit, so removing Aspire later cannot break `AddAppSettings`.
- **CoreDesign.Shared no longer references `Microsoft.EntityFrameworkCore` or `Ulid`.** Shared never used either, and no Shared API exposes them, so your code does not change. One case needs a line in your project file: a project that uses EF Core or Ulid types **without referencing them**, and was getting them only through Shared, now fails to compile with CS0246. Add `Microsoft.EntityFrameworkCore` (10.x) or `Ulid` to that project. Projects that use CoreDesign.Data get both from it, as before. This is the one deliberate exception to "minor releases never break": it only affects references a project relied on without declaring, and it is announced here and in the Shared README. A project referencing Shared or Logging now restores 64 packages instead of 69.
- **EF Core stays on 10.0.15.** A dependency update on the development branch had moved CoreDesign.Data and Shared to EF Core 11.0.0 while the PostgreSQL provider for EF Core 11 is still a release candidate. It was reverted before release; no published package was affected.
- **Dependency checks in the test suite.** Every package's dependencies, the reason for each, and the number of packages it brings into a project are recorded in `dependencies.allowed.json`. A new test project fails when a project file and the list disagree, when two projects use different versions of a package, or when EF Core leaves 10.x without a deliberate decision.

**Coming in CoreDesign 12.0 (the .NET 12 release):** CoreDesign.Shared drops `Aspire.Hosting.AppHost` and `MessagePack` (11 packages instead of 64), and CoreDesign.Logging stops referencing CoreDesign.Shared (no packages at all). If your project uses Aspire types, `Union<...>` or the result records, reference those packages directly now; then the upgrade needs no changes. The plan and its reasoning: [CoreDesign-Dependency-Proposal.md](CoreDesign-Dependency-Proposal.md).

### CoreDesign.UserJourney

- **Workbook: API calls no longer show as page views in single-page apps.** The timeline and "Most viewed pages" counted every signed-in `GET /...` request as a page view. In a React, Angular or Vue app those requests are API calls. A new **Page views** picker defaults to **Auto**: an app that receives browser page events gets its page views from those events only, and other apps (Blazor, MVC, Razor Pages) count their GET requests as before. **GET requests and browser events** restores the previous behaviour.
- **Workbook: clearer data change labels.** Requests are labelled with the whole route template minus its parameters (`POST /orders/{id}/items` is now "Created orders/items" instead of "Created orders"). Outgoing calls with no matching request keep the first path segment, since their names contain real IDs. Saved copies of the workbook keep the old labels until they are replaced with the new file.
- **Docs: sampling.** `UseAzureMonitor()` and `UseAzureMonitorExporter()` default to `TracesPerSecond = 5`, which overrides `SamplingRatio`. The docs now set `TracesPerSecond = null` as well as `SamplingRatio = 1.0F`; following the old docs still dropped traces above 5 per second.
- **Docs: duplicate requests on App Service.** A troubleshooting entry for App Service's built-in Application Insights agent, which records every request a second time without the user.

- **Workbook: Clicks without a name.** A new report lists browser clicks recorded as `(unnamed ...)`, grouped by page, so missed `data-journey` names can be found and fixed.

### @coredesign.dev/user-journey

- **`autoClickNames`** (opt-in): clicks on buttons, links and other clickable elements without `data-journey` are recorded instead of dropped. They are named from `data-testid`, `aria-label`, `name` or `id` (or a list you choose), or recorded as `(unnamed button)`, `(unnamed link)` and so on. Element text is never used. An explicit `data-journey` always wins, so existing names do not change.
- **`warnUnnamed`**: a development-time console warning the first time each unnamed element is clicked.
- **`data-journey-ignore`** (`ignoreAttribute`): leaves an element or area out of auto-naming, warnings and the test helper.
- **`@coredesign.dev/user-journey/testing`**: `assertJourneyNames(container)` fails a test when a clickable element has no journey name; `findUnnamedClickables(container)` returns them.

With every option at its default, the package records exactly what it did before.

Reported by the TMS team.

## CoreDesign 11.0.1 (.NET 11 Release)

Every CoreDesign package now targets .NET 11 and C# 15. This release adds first-class support for C# 15 union types, a new user journey package family for following what each signed-in user views and does, and more control over configuration. Applications on .NET 10, or that want to keep their code unchanged, can stay on the previous versions: they target .NET 10 and also run on the .NET 11 runtime.

Upgrade guide: [CoreDesign.NET11-migration.md](CoreDesign.NET11-migration.md).

**11.0.0 was withdrawn.** It was published briefly, before the configuration and user journey features below were finished, and unlisted before anyone downloaded it. 11.0.1 is the first supported .NET 11 release. Reference 11.0.1 or later.

**Versioning:** starting with this release, every CoreDesign package shares one version number, and the major version matches the .NET version it targets. CoreDesign 11.x targets .NET 11. Minor and patch releases (11.1.0, 11.0.2) never contain breaking changes; breaking changes wait for the next .NET major version, and anything being removed is marked obsolete first.

### New

- **CoreDesign.UserJourney** (new package): per-user activity tracking on OpenTelemetry. Tags every request with the signed-in user and client IP, drops health probes, strips query strings, records what a page showed (`Journey.Viewed`), and maps an endpoint browser apps send page views and clicks to. Includes an Application Insights workbook.
- **CoreDesign.UserJourney.Blazor** (new package): links Blazor Server clicks and navigation, which travel over SignalR, to the signed-in user; adds the `JourneyView` component.
- **@coredesign.dev/user-journey** (new npm package): page views and `data-journey` clicks from React and other single-page apps, with no dependencies.
- **`AddAppSettings(o => o.SettingsName = "LOCAL")`**: choose the settings file name independently of the environment name, also through the `AppSettings:Name` configuration value. The loaded file is logged at startup.
- **`IdentityApi:EnableLocalTokenInjection`**: an explicit switch for local bearer token injection, instead of relying only on the environment name.
- **`IPAddress.IsPrivate()` and `IsInternal()`** in CoreDesign.Shared, for exempting internal traffic from rate limiting.
- **CoreDesign skill for AI coding agents** (`skills/coredesign` in the repository): teaches agents such as Claude Code to set up and extend CoreDesign projects correctly. See [skills/README.md](skills/README.md).

### Breaking Changes

- **All packages target `net11.0` only.** Consuming projects must target `net11.0` and build with the .NET 11 SDK.
- **`CoreDesign.Logging` no longer depends on OneOf.** Projects that use OneOf without referencing it directly fail with CS0246 until they add `dotnet add package OneOf`. OneOf results are still logged per case.
- **`CoreDesign.Shared` adds a `Success` record.** Files that import both `OneOf.Types` and `CoreDesign.Shared.Infrastructure` and mention `Success` fail with CS0104 (ambiguous reference).
- **`CoreDesign.SeedTool` requires the .NET 11 runtime.**
- **`AddAppSettings` no longer overrides environment variables, user secrets or command-line arguments.** Its `appsettings` files used to be added after every other configuration source, so they won over App Service settings, Docker environment variables and user secrets. They now sit where .NET's own `appsettings` files do, so those sources override them as in any .NET app. If you relied on a JSON value beating an environment variable, remove the environment variable.
- **`CoreDesign.Identity.Client` requires `Microsoft.OpenApi` 3.x** (required by `Microsoft.AspNetCore.OpenApi` 11). Projects that reference or pin `Microsoft.OpenApi` 2.x fail restore with NU1605 until they move to 3.x.

### Also Worth Knowing

- **Security:** Aspire packages move from 13.4.6 to 13.6.5, fixing CVE-2026-120006 (GHSA-f7vh-h5g3-7jrh, high). `MessagePack` moves to 3.1.12, fixing GHSA-qhrr-8q5h-9q3h.
- Microsoft ASP.NET Core and `Microsoft.Extensions.*` packages move to 11.0.0. EF Core stays on 10.0.x (10.0.15) until the Npgsql provider for EF Core 11 ships a stable release.

- .NET 11 moved nine `Microsoft.Extensions.*.Abstractions` assemblies (including Logging, DependencyInjection, Configuration and Hosting) into the base framework. Projects that still reference them as packages get NU1510 warnings; remove those references. See the upgrade guide for the full list.

---

## CoreDesign.Shared 11.0.1

- Targets .NET 11.
- New `Union<T0, T1>`, `Union<T0, T1, T2>` and `Union<T0, T1, T2, T3>`: general-purpose C# 15 unions for service results, such as `Union<Cabin, NotFoundMessage>`. Each includes a `Match` method so code migrating from `OneOf<...>` keeps compiling; switch expressions are recommended for new code because the compiler checks them for exhaustiveness.
- New `Success` record, the success case for results that carry no value (replaces `OneOf.Types.Success` and `bool` success markers).
- `AddAppSettings` accepts `Action<AppSettingsOptions>`: `SettingsName` picks `appsettings.{SettingsName}.json` (falling back to the `AppSettings:Name` configuration value, then the environment name). The chosen file is logged at Information level when the host starts. With no options, the same files load as before.
- Breaking: `AddAppSettings` inserts its files directly after the host's own `appsettings` files instead of after every source, so user secrets, environment variables and command-line arguments override them.
- New `IpAddressExtensionMethods`: `IsPrivate()` (10/8, 172.16/12, 192.168/16, IPv6 fc00::/7) and `IsInternal()` (private, loopback and link-local). Both recognize IPv4 addresses in IPv6 form.
- Security fix: `MessagePack` updated from 3.1.8 to 3.1.12 to remediate a moderate-severity vulnerability (GHSA-qhrr-8q5h-9q3h).

---

## CoreDesign.Logging 11.0.1

- Targets .NET 11.
- The source generator logs C# 15 union results per case: success cases at Information, error cases at Warning, using the same type-name rules as before. It recognizes any type implementing `System.Runtime.CompilerServices.IUnion`, which covers `Union<...>` from `CoreDesign.Shared` and every union declared with the `union` keyword.
- OneOf results are still logged per case. The generator recognizes OneOf by name and emits OneOf code only for methods that already return OneOf, so it needs no reference to the package.
- Breaking: the `OneOf` package dependency has been removed. CoreDesign never used it; it was only installed for convenience. Add `OneOf` to your own project if you use it.
- The `Microsoft.Extensions.Logging.Abstractions` and `Microsoft.Extensions.DependencyInjection.Abstractions` package references were removed; .NET 11 includes both in the base framework.
- Removed a leftover package reference to an old CoreDesign.Shared version; the package depends on the matching CoreDesign.Shared release.

---

## CoreDesign.Logging.Generators 11.0.1

Adds C# 15 union support alongside the existing OneOf support. Bundled as an analyzer inside the `CoreDesign.Logging` package; not published separately.

---

## CoreDesign.Data, CoreDesign.ExceptionHandling, CoreDesign.Identity.Client, CoreDesign.Identity.Server 11.0.1

Retargeted to .NET 11.

- `CoreDesign.Identity.Client`: new `IdentityApiOptions.EnableLocalTokenInjection` (configuration key `IdentityApi:EnableLocalTokenInjection`, or the new `configure` callback on `AddIdentityClient`). Unset, injection stays on in Development only, as before. When it is on outside Development, a startup warning explains the reverse proxy risk.
- `CoreDesign.Identity.Client` now depends on `Microsoft.OpenApi` 3.11.0 (was 2.7.5), because `Microsoft.AspNetCore.OpenApi` 11 requires 3.x. See Breaking Changes above.
- `CoreDesign.Data` drops its `Microsoft.Extensions.Configuration.Abstractions` and `Microsoft.Extensions.Hosting.Abstractions` package references (now part of .NET 11) and moves EF Core to 10.0.15.

---

## CoreDesign.SeedTool 11.0.1

Retargeted to .NET 11. Breaking for tool users: running `dotnet seed` now requires the .NET 11 runtime.

---

## CoreDesign.UserJourney 11.0.1

New package. See its [README](src/CoreDesign.UserJourney/README.md).

- `AddUserJourney()`, `UseUserJourney()` and `MapUserJourneyEvents()`.
- Tags requests with `enduser.id`, `user.email`, `user.name` and the client IP; configurable claims, IP headers and tag name.
- Drops `/alive` and `/health` telemetry; removes query strings from recorded URLs.
- `Journey.Viewed(type, item)` records what a page showed.
- Browser events endpoint for single-page apps (signed-in users only, validated and size limited).
- Ships `workbooks/user-journey.workbook.json` for Application Insights.

---

## CoreDesign.UserJourney.Blazor 11.0.1

New package. See its [README](src/CoreDesign.UserJourney.Blazor/README.md).

- `AddUserJourneyBlazor()` maps each Blazor circuit to its signed-in user and adds the user to Blazor event traces.
- `JourneyView` component.

---

## @coredesign.dev/user-journey 11.0.1 (npm)

New npm package. See its [README](src/CoreDesign.UserJourney.React/README.md).

- `createUserJourney()` for any framework; `UserJourneyProvider`, `useJourneyPage` and `useUserJourney` for React.
- Batches events, sends them with the user's access token, and records `data-journey` clicks. No dependencies.

---

## CoreDesign.ExceptionHandling 1.0.0

New package. A single global `IExceptionHandler` for ASP.NET Core that maps unhandled exceptions to RFC 7807 `ProblemDetails` responses. A Roslyn source generator collects every `[ProblemMapping]` usage in the compilation, applied directly to an exception type you own, or at the assembly level with `ExceptionType` set for BCL/third-party types, and emits a compile-time dispatch table. No reflection, no hand-maintained switch statement to keep in sync with your exception types.

Zero-config out of the box: `AddCoreDesignExceptionHandling()` alone registers a fallback that returns a generic RFC 7807 500 response (`detail` included only in `Development`). `AddGeneratedProblemMappings()`, generated by the source generator and always available once the package is referenced, supersedes it as `[ProblemMapping]` attributes are added; call order between the two does not matter.

`MatchDerived` (default `true`) lets a mapping on a base exception type also cover subtypes that have no mapping of their own; the generator orders the dispatch table by inheritance depth, most derived first, so a subtype's own mapping always wins regardless of declaration order. Two `[ProblemMapping]` attributes targeting the same concrete exception type is a build error (`CDEH001`), and an assembly-level `[ProblemMapping]` missing `ExceptionType` is a build error (`CDEH002`), not a silent pick.

This is a distinct concern from `CoreDesign.Logging`: the logging decorator logs and rethrows at the service layer, while `CoreDesign.ExceptionHandling` is the last line of defense at the edge of the HTTP pipeline, catching anything that escapes and turning it into a response the caller can act on.

Full documentation: [CoreDesignUserGuide.md, Section 6](CoreDesignUserGuide.md#6-coredesignexceptionhandling).

---

## CoreDesign.ExceptionHandling.Generators 1.0.0

New package. The Roslyn source generator behind `CoreDesign.ExceptionHandling`. Bundled as an analyzer inside the `CoreDesign.ExceptionHandling` package; not published separately.

---

## CoreDesign.Data 1.2.0

### Breaking Change: UTC DateTime Conversion Now Applies to Every DateTime Property

Database providers that map `DateTime` to a timezone-aware column type (for example, Npgsql's `timestamp with time zone`) reject any `DateTime` with `Kind=Unspecified` or `Kind=Local` on write. SQL Server's `datetime2` never validated `Kind` at all, so this only surfaces once an application runs against a stricter provider, or a value happens to arrive from a source (deserialization, a flat file, a manual `new DateTime(...)`) that doesn't already carry `Kind=Utc`.

Previously, `BaseEntityConfiguration<T>` applied a UTC-normalizing value converter only to `BaseEntity.CreatedAt` and `UpdatedAt`. Any other `DateTime`/`DateTime?` property an application added to its own entities was unprotected and could still throw at the provider boundary.

`CoreDesignDbContext` now registers `UtcDateTimeConverter`/`UtcNullableDateTimeConverter` as a model-wide EF Core convention (`ConfigureConventions`), so every `DateTime` and `DateTime?` property on every entity in a consuming application's model is normalized to UTC on write and stamped `Kind=Utc` on read, automatically. `BaseEntityConfiguration<T>` no longer applies the converter explicitly to `CreatedAt`/`UpdatedAt`, it inherits the same behavior from the convention.

This is a behavior change for any application with its own `DateTime` entity properties, including ones that previously needed a manual `DateTime.SpecifyKind(..., DateTimeKind.Utc)` workaround before saving. See [CoreDesign.Data.1.1.2-to-1.2.0-migration.md](CoreDesign.Data.1.1.2-to-1.2.0-migration.md) for upgrade instructions. No EF Core migration is required, the column store type is unchanged; only how .NET reads and writes the value at the driver boundary changes.

---

## CoreDesign.Identity.Client 1.0.11

Security patch: `Microsoft.OpenApi` pinned to 2.7.5 to remediate a high-severity denial-of-service vulnerability (GHSA-v5pm-xwqc-g5wc / CVE-2026-49451, CVSS 7.5) pulled in transitively through `Microsoft.AspNetCore.OpenApi`. A crafted OpenAPI document containing a circular schema reference could exhaust the call stack and crash the process during parsing; versions 2.7.5+ are patched. Also fixed a nullable-reference warning (CS8602) in the test suite.

---

## CoreDesign.Logging 1.2.4

Fixed the source generator dropping nullable reference-type annotations (`?`) on generated decorator method return, parameter, and property types. This desynced generated signatures from the source interface and produced CS8613/CS8603 warnings when decorating interfaces with nullable members.

---

## CoreDesign.Data 1.1.2

`PurgeBeforeSeed` now logs a `Warning` instead of `Information` when it purges a table, with an explicit message that the operation is destructive and must never be enabled against a Production database. XML documentation on `MigrationWorker`, `AddMigrationWorker`, and the purge method carries the same caution. The `CoreDesign.SeedTool` README and `CoreDesignUserGuide.md` have been corrected: the previously documented "add to PurgeBeforeSeed, then deploy" workflow is now scoped to non-Production environments only. `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `Microsoft.Extensions.Configuration.Abstractions`, and `Microsoft.Extensions.Hosting.Abstractions` updated from 10.0.9 to 10.0.10.

---

## CoreDesign.SeedTool 1.0.2

Packaged against the updated `CoreDesign.Data` 1.1.2. No changes to the tool itself.

---

## CoreDesign.Shared 1.0.5

Dependency updates: `Aspire.Hosting.AppHost` updated from 13.4.3 to 13.4.6. `Microsoft.EntityFrameworkCore` and related `Microsoft.Extensions.*` packages updated from 10.0.9 to 10.0.10. `MessagePack` updated from 3.1.7 to 3.1.8.

---

## CoreDesign.Logging 1.2.3

Dependency updates: `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions` updated from 10.0.9 to 10.0.10.

---

## CoreDesign.Logging.Generators 1.0.4

Version alignment with this release. Bundled as an analyzer inside the `CoreDesign.Logging` package; not published separately. No dependency changes.

---

## CoreDesign.Identity.Server 1.0.10

Dependency update: `System.IdentityModel.Tokens.Jwt` updated from 8.19.1 to 8.19.2.

---

## CoreDesign.Identity.Client 1.0.10

Dependency updates: `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.AspNetCore.OpenApi`, and `Microsoft.Extensions.Http` updated from 10.0.9 to 10.0.10.

---

## CoreDesign.Logging 1.2.0

### Breaking Change: Logging Middleware Removed

`LoggingMiddleware<T>`, `ILoggable`, `TruncateLogAttribute`, and the `AddWithLogging` extension methods have been removed. These were deprecated in 1.1.0 when the source-generator-based `[LoggingDecorator]` approach shipped.

**Migration:** Replace `AddWithLogging` registrations with `[LoggingDecorator]` on service interfaces and a single `services.DecorateWithLogging()` call at startup. See the [1.1.0 migration guide](CoreDesign.Logging.1.0.5-to-1.1.0-migration.md) for step-by-step instructions.

---

## CoreDesign.Shared 1.0.4

Security patch: `MessagePack` pinned to 3.1.7 to address a high-severity transitive vulnerability (GHSA-hv8m-jj95-wg3x) introduced through the `Aspire.Hosting.AppHost` dependency chain. All Microsoft packages updated from 10.0.8 to 10.0.9.

---

## CoreDesign.Logging 1.2.2

Dependency updates: `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions` updated from 10.0.8 to 10.0.9. `CoreDesign.Shared` dependency updated to 1.0.4.

---

## CoreDesign.Logging.Generators 1.0.3

Dependency update: `Microsoft.CodeAnalysis.CSharp` updated from 4.3.1 to 5.3.0.

---

## CoreDesign.Data 1.1.1

Dependency updates: `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `Microsoft.Extensions.Configuration.Abstractions`, and `Microsoft.Extensions.Hosting.Abstractions` updated from 10.0.8 to 10.0.9.

---

## CoreDesign.Identity.Client 1.0.9

Dependency updates: `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.AspNetCore.OpenApi`, and `Microsoft.Extensions.Http` updated from 10.0.8 to 10.0.9.

---

## CoreDesign.Identity.Server 1.0.9

Minor release for version alignment. No functional changes.

---

## CoreDesign.SeedTool 1.0.0

New package. A `dotnet tool` for exporting live entity data to `MigrationWorker`-compatible seed files and comparing seed files against a live database.

**Commands:**

| Command | Description |
|---|---|
| `dotnet seed setup` | Interactive setup: creates `coredesign.seedtool.json` |
| `dotnet seed export [entities...]` | Exports entity data from the database to JSON seed files |
| `dotnet seed diff [entities...]` | Compares seed files to the current database; exit code 2 when differences found |
| `dotnet seed help <command>` | Shows help for a specific command |

**Setup:** `dotnet seed setup` guides you through choosing a connection mode. Four modes are available:

| Mode | How it works |
|---|---|
| Project config | Reads the full connection string (and resolves `{ParameterName}` placeholders) from the app's own config stack: `appsettings.json`, `appsettings.Development.json`, and user secrets. Nothing is stored in `coredesign.seedtool.json`. Works for Aspire AppHost projects and non-Aspire apps alike. |
| Template + user secrets | Stores a connection string template in `coredesign.seedtool.json` with `{password}` as a placeholder. The password is read at runtime from a specified project's user secrets. |
| Template only | Stores a template in `coredesign.seedtool.json`. The password is supplied at runtime via `--password` or `SEEDTOOL_PASSWORD`. |
| Direct | Stores the full connection string including the password. Not suitable for committed config files. |

After setup, `dotnet seed export` and `dotnet seed diff` require no additional flags.

**Factory implementation** (one-time, in the application project):

```csharp
public class AppSeedFactory : CoreDesignSeedFactory<AppDbContext>
{
    protected override void Configure(DbContextOptionsBuilder<AppDbContext> builder, string cs)
        => builder.UseNpgsql(cs);  // or UseSqlServer, UseSqlite, etc.

    protected override AppDbContext Create(DbContextOptions<AppDbContext> options)
        => new(options);
}
```

### Known issue: entity rename or namespace change breaks seed file matching

Seed files are named using the entity's fully qualified type name. If an entity is renamed or moved to a different namespace, the existing seed file no longer matches and the migration service will silently skip it. Run `dotnet seed diff` after any such refactor to surface the mismatch immediately, then `dotnet seed export` to regenerate the files under the correct names.

### Known issue: SQL Server on Docker for Windows, connection refused when using `localhost`

Docker on Windows binds published ports to `127.0.0.1` by default. On Windows 11, `localhost` may resolve to IPv6 (`::1`) first. Because the Docker listener is IPv4-only, the connection is actively refused even though the container is running.

Use `127.0.0.1` in place of `localhost` in the connection string stored in user secrets or `coredesign.seedtool.json`:

```
Server=127.0.0.1,1433;Database=mydb;User Id=sa;Password=...;TrustServerCertificate=True
```

---

## CoreDesign.Data 1.1.0

### Breaking Changes

**Repository methods no longer accept a `userId` parameter.** `AuditInterceptor` (introduced in 1.0.3) sets `CreatedBy` and `UpdatedBy` automatically on every `SaveChanges` call. Passing `userId` manually is no longer needed and the parameter has been removed from all `ICudRepository` methods. This is a compile-time error: update every call site by removing the `userId` argument.

Before:
```csharp
await cudRepository.InsertAsync(entity, userId, cancellationToken);
await cudRepository.UpdateAsync(entity, userId, cancellationToken);
await cudRepository.DeleteAsync(id, userId, cancellationToken);
```

After:
```csharp
await cudRepository.InsertAsync(entity, cancellationToken);
await cudRepository.UpdateAsync(entity, cancellationToken);
await cudRepository.SoftDeleteAsync(id, cancellationToken);
```

**`DeleteAsync` renamed to `SoftDeleteAsync`; `DeleteRangeAsync` renamed to `SoftDeleteRangeAsync`.** The behavior is unchanged: the entity's `IsDeleted` flag is set to `true` and the row is not removed. The rename reflects that soft-delete is one of several delete strategies now available.

**`BaseEntityExtensionMethods` removed.** The `InitializeAuditFields` and `UpdateAuditFields` extension methods on `BaseEntity` have been removed. `AuditInterceptor` owns all audit field management. Remove any direct calls to these methods.

**`IReadRepository` nullable annotations.** Optional parameters (`whereExpression`, `orderBy`, `includes`) are now annotated `?`. `GetAsync` and `GetAttachedAsync` now return `T?` instead of `T`. Projects with `Nullable` enabled may see new nullability warnings at call sites.

---

### New: Cascade Delete Methods

Two cascade variants have been added to `ICudRepository<TContext, T>`:

| Method | Behavior |
|---|---|
| `SoftDeleteCascadeAsync(Ulid id, ...)` | Sets `IsDeleted = true` on the entity and all `BaseEntity`-typed collection navigation children, recursively. |
| `HardDeleteCascadeAsync(Ulid id, ...)` | Physically removes the entity and all `BaseEntity`-typed collection navigation children. Uses `IgnoreQueryFilters()` so soft-deleted children are also removed. |

Both methods load child collections from the database before acting on them. For large graphs, prefer database-level cascade rules over these methods.

---

### New: `PurgeBeforeSeed` on `MigrationWorker`

`AddMigrationWorker` now accepts an optional `purgeBeforeSeed` parameter and reads a matching configuration array. Entity types listed by short or fully qualified name have their entire table cleared before their seed file is applied.

**Via appsettings:**

```json
"MigrationWorker": {
  "PurgeBeforeSeed": [ "SiteContent", "SiteSettings" ]
}
```

**Via environment variable (Aspire / Docker):**

```
MigrationWorker__PurgeBeforeSeed__0=SiteContent
```

**Via code:**

```csharp
builder.AddMigrationWorker<AppDbContext>(purgeBeforeSeed: ["SiteContent"]);
```

Both sources are merged. `PurgeEntitiesAsync` uses `ExecuteDeleteAsync` on relational providers and falls back to load-then-remove on non-relational providers such as the in-memory database used in tests.

This feature enables the `dotnet seed export` → commit → deploy workflow to replace managed content rather than only fill gaps. Add an entity to `PurgeBeforeSeed` before deploying an updated seed file; remove it afterward to restore insert-only behavior.

---

### New Tests

**`MigrationWorkerPurgeTests`** (5 new tests)

- `PurgeEntitiesAsync` removes all rows including soft-deleted rows.
- `PurgeEntitiesAsync` is idempotent when the table is already empty.
- `SeedFromDirectoryAsync` clears the table before seeding when matched by fully qualified type name.
- `SeedFromDirectoryAsync` clears the table before seeding when matched by short class name.
- `SeedFromDirectoryAsync` does not purge when the type is not listed in `PurgeBeforeSeed`.

---

## CoreDesign.Data 1.0.3

### Audit Infrastructure

`CoreDesign.Data` now ships a complete audit and extensibility layer:

- `AuditInterceptor`: EF Core `SaveChangesInterceptor` that automatically sets `CreatedAt`, `CreatedBy`, `UpdatedAt`, and `UpdatedBy` on every `SaveChanges` call. On insert, audit fields are filled only when `CreatedAt` is at its default value, so seeded data with explicit audit values is preserved unchanged. On update, only `UpdatedAt` and `UpdatedBy` are changed; `CreatedBy` is never overwritten.
- `ICurrentUserAccessor`: Interface the consuming application implements to supply the current user's ID to the interceptor.
- `SystemUserAccessor`: Built-in `ICurrentUserAccessor` that returns `Guid.Empty`. Use this in migration services and test projects where there is no authenticated user.
- `CoreDesignDataExtensions.AddCoreDesignData<TCurrentUserAccessor>()`: Registers `ICurrentUserAccessor` (as a singleton) and `AuditInterceptor` (as a singleton) in a single call. Wire the interceptor into the DbContext via `AddInterceptors(sp.GetRequiredService<AuditInterceptor>())` when configuring the DbContext pool.
- `CoreDesignDbContext`: Abstract `DbContext` base class. Inherit from this instead of `DbContext` directly.

### Registration

```csharp
builder.Services.AddHttpContextAccessor();
builder.Services.AddCoreDesignData<AppCurrentUserAccessor>();

builder.Services.AddDbContextPool<AppDbContext>((sp, options) =>
    options.UseSqlServer(connectionString)
        .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));
```

For migration services and background workers where there is no HTTP context, use `SystemUserAccessor` instead of a custom implementation:

```csharp
builder.Services.AddCoreDesignData<SystemUserAccessor>();
```

### New Tests

Twelve new tests cover the audit infrastructure:

**`AuditInterceptorTests`**

- Sets `CreatedAt`, `CreatedBy`, `UpdatedAt`, and `UpdatedBy` on insert.
- Preserves explicit audit values when `CreatedAt` is already set (seed data preservation).
- Does not modify `CreatedBy` on update.
- Updates `UpdatedAt` and `UpdatedBy` on update.

**`SystemUserAccessorTests`**

- `UserId` returns `Guid.Empty`.
- Return value is consistent across multiple calls.
- Implements `ICurrentUserAccessor`.

**`CoreDesignDataExtensionsTests`**

- `AddCoreDesignData` registers `ICurrentUserAccessor` resolving to the configured type.
- `AddCoreDesignData` registers `AuditInterceptor`.
- Both are registered as singletons.
- Returns `IServiceCollection` for chaining.

**`CudRepositoryTests` (expanded)**

- `HardDeleteAsync` removes the entity from the database.
- `HardDeleteAsync` returns false when the entity does not exist.
- `HardDeleteAsync` can delete a previously soft-deleted entity.

---

## CoreDesign.Shared 1.0.3

Dependency update: `Aspire.Hosting.AppHost` updated from 13.3.2 to 13.4.2.

---

## CoreDesign.Logging 1.1.2

Dependency update: `CoreDesign.Shared` dependency updated from 1.0.2 to 1.0.3.

---

## CoreDesign.Identity.Server 1.0.8

Dependency update: `System.IdentityModel.Tokens.Jwt` updated from 8.18.0 to 8.19.1.

---

## CoreDesign.Identity.Client 1.0.8

No new functionality. Minor release for version alignment.

---

## Sample Application

### Logging Registration Moved to Infrastructure

`AddWithLogging(assembly)` was moved from `ModuleConfig.cs` into `Configuration.cs` (infrastructure setup). Because it is called during builder configuration rather than inside a feature module registration, every class in the assembly that implements `ILoggable` is covered automatically, including any new features added by developers. Adding a new handler no longer requires a corresponding line in `ModuleConfig.cs`.

### Blazor Home Page: Claims Display

The home page now correctly displays the authenticated user's name and all JWT claims. Two changes were required:

- `AddCascadingAuthenticationState()` was added to `Configuration.cs`. Without this, the cascading `Task<AuthenticationState>` parameter that `Home.razor` depends on was not available, so the component could not read the user's identity.
- `WeatherForecasts.razor` was changed from `@rendermode InteractiveServer` to `@rendermode @(new InteractiveServerRenderMode(prerender: false))`. Prerendering runs before the SignalR circuit is established and the authenticated user identity is not yet available at that point. Disabling prerender ensures the component runs only during the interactive phase, when the full auth context and bearer token are present.

---

## CoreDesign.Logging 1.1.0

### Source Generator: `[LoggingDecorator]`

A new Roslyn incremental source generator replaces the need to write logging decorators by hand. Place `[LoggingDecorator]` on any interface and the generator produces a complete decorator class at compile time.

```csharp
[LoggingDecorator]
public interface ICreateForecastHandler
{
    Task<OneOf<WeatherForecast, BadRequestMessage>> CreateAsync(Request request, Guid userId, CancellationToken ct);
}
```

The generated decorator (`CreateForecastHandlerLoggingDecorator`) is a plain sealed class that:

- Accepts `ILoggerFactory` in its constructor and creates a logger named after the interface
- Logs each method invocation at Information with all parameter values
- Logs successful return values at Information
- Logs `Task` (non-generic) completions at Information as "completed"
- Logs `OneOf<...>` arms at Information or Warning depending on the arm type name (Warning for types containing `NotFound`, `BadRequest`, `Error`, `Failure`, `Unauthorized`, `Forbidden`, `Conflict`, or `InvalidOperation`)
- Catches any exception, logs it at Error, and rethrows
- Honors `[Suppress]` (skips all logging for a method) and `[Redact]` (replaces a parameter value with `"[REDACTED]"`)

### `DecorateWithLogging()` Extension

A companion `LoggingDecoratorExtensions.g.cs` is also generated containing a `DecorateWithLogging()` extension method on `IServiceCollection`. It calls `LoggingDecoratorRegistration.Decorate<TInterface, TDecorator>(services)` for every interface marked with `[LoggingDecorator]` in the project. A single call during startup registers all decorators:

```csharp
services.DecorateWithLogging();
```

### Generator Project

The generator ships as a separate `CoreDesign.Logging.Generators` project targeting `netstandard2.0`. It is embedded in the `CoreDesign.Logging` NuGet package as a Roslyn analyzer so consuming projects do not need an explicit reference to the generator project. The generator uses incremental generation (`IIncrementalGenerator`) and `ForAttributeWithMetadataName` for efficient builds.

### Native AOT Compatibility

Generated decorators contain no reflection, no `DispatchProxy`, and no `MakeGenericMethod` calls. They are fully compatible with .NET Native AOT publishing targets.

### Generic Interface Support

The generator fully supports generic interfaces. The generated decorator class carries the same type parameters and constraint clauses as the interface:

```csharp
[LoggingDecorator]
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveAsync(T entity, CancellationToken ct);
}
```

Produces `RepositoryLoggingDecorator<T> : IRepository<T> where T : class`. The generated `DecorateWithLogging()` extension uses `LoggingDecoratorRegistration.Decorate(services, typeof(IRepository<>), typeof(RepositoryLoggingDecorator<>))` so all concrete registrations of a generic interface are covered by a single call.

### Interface Properties and Indexers

Properties and indexers declared on a decorated interface are implemented as pure pass-throughs in the generated decorator. They compile correctly and delegate to the inner implementation. No logging is emitted for property access; logging applies only to ordinary methods.

### Sample Application Updated

The Sample API was updated to use the source generator. Each handler interface is marked with `[LoggingDecorator]` and the `ILoggable` marker interface has been removed from implementations. The `AddWithLogging(assembly)` call in the infrastructure configuration was replaced with a single `services.DecorateWithLogging()` call in the module configuration.

Log output size is now controlled through Serilog's `Destructure` configuration in `appsettings.json` rather than per-method `[TruncateLog]` attributes:

```json
"Serilog": {
  "Destructure": [
    { "Name": "ToMaximumDepth", "Args": { "maximumDestructuringDepth": 5 } },
    { "Name": "ToMaximumStringLength", "Args": { "maximumStringLength": 500 } },
    { "Name": "ToMaximumCollectionCount", "Args": { "maximumCollectionCount": 10 } }
  ]
}
```

This applies consistently across all handlers and all sinks, and the limits can be overridden per environment in the appropriate `appsettings.{Environment}.json` file.

### `[TruncateLog]` Not Supported by Generator

The `[TruncateLog]` attribute is specific to `LoggingMiddleware` and is not supported by the generated decorators. The Serilog `Destructure` configuration shown above is the recommended replacement. It operates at the sink level rather than the decorator level, which means limits are configured once, apply uniformly, and require no interface changes to adjust.

### Proxy Middleware Retained

`LoggingMiddleware<T>`, `ILoggable`, and all related proxy infrastructure remain available. Existing projects using the proxy do not need to migrate.

---

## CoreDesign.Logging 1.0.5

### Serialization Robustness in `FormatResult`

Two cases caused the logging middleware to fail silently or throw during result serialization.

**Circular references.** Objects where a parent holds a reference to a child that holds a reference back to the parent (common in entity graphs and domain models) caused `JsonSerializer` to throw a `JsonException`. That exception propagated out of `FormatResult`, breaking logging for the entire method call. The serializer is now configured with `ReferenceHandler.IgnoreCycles`. When a cycle is detected the back-reference is written as `null` rather than throwing, and serialization completes normally.

**Excessive nesting depth.** Deeply nested objects (recursive trees, deeply composed DTOs) produced either extremely verbose log output or, in extreme cases, stack pressure. The `Utf8JsonWriter` is now configured with `MaxDepth = 8`. When an object exceeds that depth the writer stops and the partial JSON captured so far is used. The log suffix changes to signal the truncation reason:

| Condition | Suffix |
| --- | --- |
| Depth limit exceeded, output within length limit | `... [depth limit reached]` |
| Depth limit exceeded, output also over length limit | `... [truncated, depth limit reached]` |
| Depth limit not exceeded, output over length limit | `... [truncated, total N chars]` (unchanged) |

### New Dependency

`CoreDesign.Shared` 1.0.2 is now a direct dependency of `CoreDesign.Logging`.

---

## CoreDesign.Logging 1.0.4

### `ILoggable` Marker Interface

A new `ILoggable` marker interface allows any class to opt into automatic logging registration, regardless of naming convention. The interface carries no members; its presence on a class is the only signal the registration machinery uses.

```csharp
public class CreateForecastHandler(...) : ICreateForecastHandler, ILoggable { ... }
public class GetForecastHandler(...) : IGetForecastHandler, ILoggable { ... }
```

### Assembly-Scanning Overload for `AddWithLogging`

A new overload of `AddWithLogging` accepts an `Assembly` and registers a logging proxy for every non-abstract class in that assembly that implements `ILoggable`:

```csharp
services.AddWithLogging(typeof(Program).Assembly);
```

The overload pairs each `ILoggable` class with each of its non-marker interfaces and calls the existing generic overload for each pair. The optional `ServiceLifetime` parameter works the same as on the explicit overload:

```csharp
services.AddWithLogging(typeof(Program).Assembly, ServiceLifetime.Scoped);
```

Logging is no longer limited to service classes. Handlers, query objects, and any other application class can participate by implementing `ILoggable`.

---

## CoreDesign.Identity.Client 1.0.7

### Permission-Based Authorization

Authorization is now permission-based rather than role-based. Named authorization policies (such as `AdminOnly` or `UserOrAdmin`) are gone. Endpoints declare their required permission by passing a permission string directly to `RequireAuthorization()`:

```csharp
app.MapGet("/items", Handler.HandleAsync).RequireAuthorization("items:read");
app.MapPost("/items", Handler.HandleAsync).RequireAuthorization("items:write");
```

Three new types support this model:

| Type | Description |
| --- | --- |
| `PermissionRequirement` | An `IAuthorizationRequirement` that carries a permission string. |
| `PermissionAuthorizationHandler` | Checks the `permissions` claim in the bearer token against the required permission string. Succeeds when the claim is present and matches exactly. |
| `PermissionAuthorizationPolicyProvider` | Extends `DefaultAuthorizationPolicyProvider`. Returns any explicitly registered named policy unchanged. For any other policy name it creates a policy on demand that requires authentication and the matching `permissions` claim. |

`AddIdentityClient` now calls `AddPermissionAuthorization` automatically. For production auth providers that do not go through `AddIdentityClient`, call it explicitly:

```csharp
if (builder.Environment.IsDevelopment())
    builder.Services.AddIdentityClient(builder.Configuration);
else
{
    builder.AddAzureEntraAuthentication();
    builder.Services.AddPermissionAuthorization();
}
```

`AddPermissionAuthorization` also sets a fallback policy that requires every user to be authenticated, so anonymous access is denied by default without needing `[Authorize]` on every endpoint.

### Bug Fix: Registration Order

`AddPermissionAuthorization` previously used `TryAddSingleton` and `TryAddScoped` to register the policy provider and handler. Both calls were no-ops because `AddAuthorization` (called first inside `AddPermissionAuthorization`) had already registered `DefaultAuthorizationPolicyProvider` and `PassThroughAuthorizationHandler` for those service types. The provider is now registered with `AddSingleton` so it overrides the default, and the handler is registered with `TryAddEnumerable` (the correct pattern for adding to the authorization handler collection).

### Dual Configuration Section Support

The client now reads issuer and audience from both `CoreDesign:Identity` and `CoreDesign:IdentityWebHost` configuration sections. `CoreDesign:IdentityWebHost` takes precedence when both are present. This makes client configuration symmetric with the server's standalone web host pattern: a single `CoreDesign:IdentityWebHost` block configures both sides without duplication.

### Dependency Updates

- `Microsoft.AspNetCore.Authentication.JwtBearer` upgraded from 10.0.6 to 10.0.8.
- `Microsoft.AspNetCore.OpenApi` upgraded to 10.0.8.
- `Microsoft.Extensions.Http` upgraded from 10.0.0 to 10.0.8.

### Breaking Changes

- Named role-based authorization policies (`AdminOnly`, `UserOrAdmin`, etc.) are no longer created. Replace any `RequireAuthorization("PolicyName")` calls with `RequireAuthorization("permission:string")`.
- The `identities.json` `roles` field is replaced by `permissions`. See the CoreDesign.Identity.Server 1.0.7 entry.

---

## CoreDesign.Identity.Server 1.0.7

### Permissions Replace Roles

Issued tokens now carry `permissions` claims instead of `roles` claims. Each entry in the identity record's `permissions` array becomes its own `permissions` claim in the JWT. The `GET /connect/userinfo` endpoint also returns permissions under the `permissions` JSON property.

The `identities.json` file format changes accordingly: replace the `roles` array with a `permissions` array in every identity record.

**Before:**

```json
{
  "userId": "11111111-1111-1111-1111-111111111111",
  "username": "admin@example.local",
  "password": "Password1!",
  "email": "admin@example.local",
  "name": "Admin User",
  "givenName": "Admin",
  "familyName": "User",
  "roles": [ "Admin", "AppUser" ],
  "customClaims": {}
}
```

**After:**

```json
{
  "userId": "11111111-1111-1111-1111-111111111111",
  "username": "admin@example.local",
  "password": "Password1!",
  "email": "admin@example.local",
  "name": "Admin User",
  "givenName": "Admin",
  "familyName": "User",
  "permissions": [ "items:read", "items:write" ],
  "customClaims": {}
}
```

Permission strings are arbitrary and must match the strings passed to `RequireAuthorization()` in the API.

### Authorization Code with PKCE

The identity server now implements the full Authorization Code with PKCE flow, making it compatible with Blazor Server and other browser-based applications that use ASP.NET Core's built-in OIDC middleware.

Two new endpoints handle the browser login flow:

| Endpoint | Purpose |
| --- | --- |
| `GET /connect/authorize` | Renders the hosted login form for a given OIDC request |
| `POST /connect/authorize` | Processes form submission, validates credentials, issues an authorization code, and redirects back to the client |

The `POST /connect/token` endpoint now also handles the `authorization_code` grant type in addition to the existing `password` grant. Code exchange validates the `code_verifier` against the stored PKCE challenge and consumes the code so it cannot be reused.

New internal types supporting the flow:

- `AuthorizeRequest`: Parses OIDC request parameters from query string or form.
- `AuthorizationCodeTicket`: Stores the full authorization code state including the PKCE challenge and a five-minute expiration.
- `AuthorizationCodeStore`: In-memory store with `Issue()` and `TryConsume()` methods. `TryConsume()` validates the PKCE verifier before returning the ticket.
- `AuthorizeEndpoint`: The full endpoint handler. Renders the login form on GET, validates credentials and issues a code on POST, and redirects to the registered redirect URI on success or re-renders the form with an error on failure.

### Client Store

Browser-based login requires registered clients. A new `IClientStore` interface and a built-in JSON file implementation allow the server to enforce per-client rules at both the authorization and token endpoints.

Register the built-in store:

```csharp
builder.Services.AddJsonFileClientStore("clients.json");
```

Each `ClientRecord` in `clients.json` controls:

| Field | Description |
| --- | --- |
| `clientId` | Unique identifier. Case-sensitive. |
| `clientSecret` | Optional shared secret for confidential clients. |
| `tokenEndpointAuthMethod` | `"none"` for public clients, `"client_secret_post"` for confidential clients. |
| `allowedGrantTypes` | `"authorization_code"` for browser flows, `"password"` for service-to-service. |
| `allowedRedirectUris` | Pre-registered redirect URIs. Exact string match. Required for authorization code clients. |
| `allowedPostLogoutRedirectUris` | Pre-registered post-logout redirect URIs. |
| `allowedScopes` | Scopes this client may request. |
| `requirePkce` | When `true`, `/connect/authorize` rejects requests without a valid `code_challenge`. Always set to `true` for browser-based clients. |

To use a custom backing store implement `IClientStore` and register it directly:

```csharp
builder.Services.AddSingleton<IClientStore, MyClientStore>();
```

### Standalone Web Host Pattern

A new registration path, `AddIdentityServerWebHost` and `MapIdentityServerWebHost`, sets up the full identity server stack from a single configuration section. It registers both JSON file stores, enables CORS, serves a landing page at `/`, and mounts all OIDC endpoints.

```csharp
builder.Services.AddIdentityServerWebHost(builder.Configuration);
var app = builder.Build();
app.MapIdentityServerWebHost();
```

Configuration lives under `CoreDesign:IdentityWebHost`:

| Key | Default | Description |
| --- | --- | --- |
| `Issuer` | _(required)_ | Placed in `iss` claim and returned by the discovery endpoint. Must match the server's reachable URL. |
| `Audience` | _(required)_ | Placed in `aud` claim of access tokens. Typically the API's base URL. |
| `KeyId` | `coredesign-dev-signing-key` | `kid` header on the JWT and JWKS entry. |
| `TokenLifetimeHours` | `8` | Token validity window in hours. |
| `IdentitiesFilePath` | `identities.json` | Path to the identities file, relative to output directory. |
| `ClientsFilePath` | `clients.json` | Path to the clients file, relative to output directory. |

The existing `AddIdentityServer` and `MapIdentityEndpoints` path remains available for embedding the endpoints in a larger application or for finer-grained control.

### Template Customization

The login form, error banner, and landing page are now fully customizable without modifying the library. A new `TemplateLoader` checks `{ContentRoot}/identity-templates/{filename}` before falling back to the embedded default. No configuration is required.

To override a template, place the file in an `identity-templates` folder and mark it to copy to output:

```xml
<None Update="identity-templates\login.html">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

**`login.html`** supports these placeholders (HTML-encoded at render time):

| Placeholder | Value |
| --- | --- |
| `{{response_type}}` | OIDC `response_type` parameter |
| `{{client_id}}` | OIDC `client_id` parameter |
| `{{redirect_uri}}` | OIDC `redirect_uri` parameter |
| `{{scope}}` | OIDC `scope` parameter |
| `{{state}}` | OIDC `state` parameter |
| `{{nonce}}` | OIDC `nonce` parameter |
| `{{code_challenge}}` | PKCE `code_challenge` |
| `{{code_challenge_method}}` | PKCE method, e.g. `S256` |
| `{{error_alert}}` | Fully rendered error banner HTML; empty string when there is no error |

**`login-error.html`** is a separate template for the error banner so it can be restyled independently of the form. It supports one placeholder:

| Placeholder | Value |
| --- | --- |
| `{{error_message}}` | HTML-encoded error text, e.g. `Invalid username or password` |

**`landing.html`** is the page served at `/` by the standalone web host. It has no dynamic placeholders.

All three default templates define colors as CSS custom properties (`--id-*` variables). Light restyling can be done by injecting a `<style>` block that overrides those variables rather than replacing the entire template.

### Separate Access Tokens and ID Tokens

The token endpoint now issues two distinct JWTs per successful authentication:

- **Access token**: audience is the API resource (`CoreDesign:Identity:Audience`). Presented to the API on every request.
- **ID token**: audience is the `client_id`. Contains the `nonce` from the authorization request. Consumed by the client application only.

APIs can validate access tokens without knowing any `client_id` values. The `nonce` claim appears only in the ID token, which is correct per the OIDC specification.

### Persistent RSA Signing Key

The RSA signing key is now persisted across restarts. On first startup the server generates an RSA key and writes it to `%APPDATA%\coredesign-identity\{keyId}.pem`. Subsequent startups load the same key from disk. This prevents token validation failures after a server restart in development scenarios.

Key generation and loading is race-condition safe. If two processes attempt to create the key simultaneously, the first writer wins and the second loads the existing file.

### OIDC Discovery Updates

The discovery document at `/.well-known/openid-configuration` has been updated:

- `response_types_supported` now returns `["code"]` only. The previous value included `"token"` and `"id_token"`, which are implicit flow response types not supported by this server.
- `grant_types_supported` now returns `["authorization_code", "password"]`.
- `code_challenge_methods_supported` is a new field returning `["S256"]`.

### UserInfo Logging

The `GET /connect/userinfo` endpoint now logs bearer token validation failures at Warning level, including the request IP address. This makes it easier to diagnose misconfigured clients during development.

### Dependency Update

`System.IdentityModel.Tokens.Jwt` upgraded from 8.8.0 to 8.18.0.

### Bug Fixes

- Fixed a 403 error that occurred during the browser-based authorization code exchange.
- Fixed the error alert box not rendering correctly after a failed login attempt in the hosted login form.

### Breaking Changes

- The `roles` property on `IdentityRecord` is removed. The `roles` claim is no longer emitted in any token. APIs that relied on `User.IsInRole()` or a role claim type of `roles` must migrate to the `permissions` claim using `PermissionAuthorizationHandler` from `CoreDesign.Identity.Client`.
- `response_types_supported` in the OIDC discovery document no longer includes `"token"` or `"id_token"`. Clients that rely on the discovery document to confirm implicit flow support will see a change.
- The authorization endpoint now validates clients against the client store. A `client_id` that is not registered in `clients.json` (or a custom `IClientStore`) is rejected with an error page.

---

## Sample Application (Permissions Refactor)

### Updated: Sample.Api

`Authorization.cs` and `EnvironmentName.cs` have been removed from `Infrastructure/`. They are replaced by `Permissions.cs`, which defines the permission constants used by all endpoints:

```csharp
public static class Permissions
{
    public const string WeatherRead  = "weather:read";
    public const string WeatherWrite = "weather:write";
}
```

Each endpoint passes the appropriate constant to `RequireAuthorization()` directly:

```csharp
app.MapGet(Paths.WeatherForecasts.GetAll, Handler.HandleAsync)
    .RequireAuthorization(Permissions.WeatherRead);

app.MapPost(Paths.WeatherForecasts.Create, Handler.HandleAsync)
    .RequireAuthorization(Permissions.WeatherWrite);
```

The pre-configured development accounts now reflect permissions instead of roles:

| Email | Password | Permissions |
| --- | --- | --- |
| admin@sampleapi.local | Password1! | weather:read, weather:write |
| user@sampleapi.local | Password1! | weather:read |

---

## Tests

### New: PermissionAuthorizationTests (CoreDesign.Identity.Client.Tests)

Eleven new tests cover the three types introduced in CoreDesign.Identity.Client 1.0.7:

**`PermissionAuthorizationHandlerTests`**

- Succeeds when the `permissions` claim matches the required permission.
- Succeeds when one of multiple `permissions` claims matches.
- Does not succeed when no `permissions` claim is present.
- Does not succeed when the claim value does not match.
- Does not succeed when the user has no claims at all.

**`PermissionAuthorizationPolicyProviderTests`**

- Returns an existing explicitly defined policy unchanged.
- Returns a permission policy for any unrecognized policy name.
- Permission policies created on demand include `DenyAnonymousAuthorizationRequirement`.

**`AddPermissionAuthorizationTests`**

- `PermissionAuthorizationPolicyProvider` is resolved as `IAuthorizationPolicyProvider`.
- `PermissionAuthorizationHandler` is included in the `IAuthorizationHandler` collection.
- The fallback policy requires an authenticated user.

### Fixed: IdentityFakers (CoreDesign.Identity.Server.Tests)

`IdentityFakers.IdentityRecord()` was referencing the removed `Roles` property. Updated to use `Permissions` with representative permission strings (`items:read`, `items:write`, `items:delete`).

### Fixed: ClientFakers (CoreDesign.Identity.Server.Tests)

`ClientFakers.cs` contained a class named `PleseClientFakers` (typo). Renamed to `ClientFakers` to match the name used by `JsonFileClientStoreTests` and `TokenEndpointTests`.

---

## CoreDesign.Data 1.0.2

### `AddMigrationWorker` Extension Method

A new `AddMigrationWorker<TContext>` extension method on `IHostApplicationBuilder` replaces the previous manual hosted-service registration. It creates and registers a `MigrationWorker<TContext>` instance in a single call, resolving `IHostApplicationLifetime` and the typed logger from the DI container automatically:

```csharp
builder.AddMigrationWorker<SampleDbContext>();
```

### Configurable Seed Directory

The seed directory is now configurable through `AddMigrationWorker`. Pass a directory path as the second argument to override the default `SeedData` folder:

```csharp
builder.AddMigrationWorker<SampleDbContext>("ReferenceData");
```

The path is relative to the working directory. If the directory does not exist at runtime the worker logs a warning and skips seeding without throwing.

### `MigrationWorker` No Longer Abstract

`MigrationWorker<TContext>` is no longer abstract. `SeedAsync` is now a `virtual` method with a built-in default implementation that delegates to `SeedFromDirectoryAsync`. Consuming projects that rely entirely on convention-based JSON seeding no longer need to create a subclass. Subclassing is still available when custom seed logic is required: override `SeedAsync` and call `SeedFromDirectoryAsync` or `SeedEntitiesAsync<T>` as needed.

### Convention-Based Seed Data Loading

A new `SeedFromDirectoryAsync` method on `MigrationWorker<TContext>` eliminates the need for subclasses to enumerate entity types explicitly. Pass a directory path and the assembly that owns your entity types; the base class scans every `*.json` file in the directory, resolves the entity type by filename, and calls `SeedEntitiesAsync<T>` for each one.

```csharp
protected override async Task SeedAsync(SampleDbContext dbContext, CancellationToken cancellationToken)
{
    await SeedFromDirectoryAsync(dbContext, "SeedData", typeof(SampleDbContext).Assembly, cancellationToken);
}
```

Each seed file must be named after the fully qualified type of the entity it contains, for example `MyApp.Orders.Models.Order.json`. Files that cannot be resolved to a `BaseEntity` subtype are skipped with a warning so unrecognized files in the directory do not cause failures. The existing `SeedEntitiesAsync<T>` path remains available for cases where explicit control over individual entity sets is needed.

---

## Sample Application

### Updated: Sample.Data.MigrationService

The `SampleMigrationWorker` subclass has been removed. The migration service now registers `MigrationWorker<SampleDbContext>` directly in `Program.cs` using `AddMigrationWorker`:

```csharp
builder.AddMigrationWorker<SampleDbContext>();
```

The worker scans the `SeedData/` output directory automatically. Adding a new seed file no longer requires any code change in the migration service: create the JSON file, name it after the fully qualified entity type (for example `Sample.Api.WeatherForecasts.Models.WeatherForecast.json`), and add it to the `.csproj` with `CopyToOutputDirectory: PreserveNewest`.

### Renamed from SampleApi to Sample

The sample solution and all project namespaces have been renamed from `SampleApi.*` to `Sample.*` to reflect the expanded scope of the reference project. The solution file is `Sample/Sample.slnx`.

### New: Sample.Identity.Web

A dedicated standalone identity server built on the new `AddIdentityServerWebHost` pattern. It hosts the OIDC login form for Blazor browser-based flows and reads users from a shared `identities.json` file. The server is pinned to HTTPS port 5003 for a stable issuer URL.

Two accounts are pre-configured:

| Email | Password | Permissions |
| --- | --- | --- |
| admin@sampleapi.local | Password1! | weather:read, weather:write |
| user@sampleapi.local | Password1! | weather:read |

### New: Sample.Blazor

An ASP.NET Core Blazor Server application that authenticates via OpenID Connect (Authorization Code with PKCE) and calls Sample.Api to display weather forecast data. Key design points:

**Authentication provider selection.** The `Blazor:AuthProvider` configuration key selects between `"Local"` (Sample.Identity.Web) and `"AzureEntra"` (Azure Entra ID) at startup, using the `IAuthProviderConfigurator` abstraction. Both options implement the same interface so the rest of the application is unaware of which provider is active.

**Authority resolution for local development.** `LocalOidcAuthConfigurator` discovers the identity server URL through a priority chain:

1. `Blazor:Oidc:Authority` (explicit override)
2. `services:SampleIdentityWeb:https:0` (Aspire service discovery, normalized format)
3. `services__SampleIdentityWeb__https__0` (Aspire service discovery, raw environment variable)
4. Connection string named `"SampleIdentityWeb"`
5. `IdentityApi:BaseUrl` (fallback for non-Aspire environments)

**Token forwarding.** `BearerTokenHandler` (a `DelegatingHandler`) reads the access token from the authenticated user's cookie and attaches it to every outbound request made by the `SampleClient` typed HTTP client. The API receives a standard Bearer token and does not need to know it originated from a Blazor cookie.

**Protected pages.** `RedirectToLogin.razor` replaces Razor's built-in `AuthorizeRouteView` behavior: unauthenticated users are redirected to `/account/login`, which triggers the OIDC challenge and redirects the browser to the identity server's login form.

**Pages:**
- `Home.razor`: Displays the authenticated user's claims and the active authentication provider name.
- `WeatherForecasts.razor`: Calls Sample.Api and displays the weather forecast data.

The Blazor app is pinned to HTTPS port 7070 so the redirect URI registered in `clients.json` remains stable across Aspire restarts.

### Updated: Sample.Api

- `Infrastructure/Configuration.cs` reorganized into focused setup methods (`AddIdentityAuthentication`, `AddAzureEntraAuthentication`, `AddDatabase`, `AddCache`, etc.).
- API is pinned to a fixed HTTPS port for consistent testing.

### Updated: Sample.Aspire.AppHost

`AppHostExtensions.cs` extracts the Aspire wiring into named helper methods:

- `AddSqlDatabase()`: SQL Server container with a persistent named volume.
- `AddIdentityWeb()`: Sample.Identity.Web at port 5003.
- `AddIdentityApi()`: Sample.Identity.Api at port 5001 with Scalar UI.
- `AddSampleApi()`: Main API with database and identity dependencies.
- `AddMigrationService()`: Migration service that runs before the API.
- `AddSampleBlazor()`: Blazor app at port 7070 with identity and API dependencies.

All services run on fixed HTTPS ports to ensure the OIDC issuer URL and redirect URIs remain stable.

### Shared Configuration Files

Client and identity store JSON files are now in a single `Sample/src/Shared/` folder, shared by all service projects. This ensures both identity server instances (Sample.Identity.Web and Sample.Identity.Api) read from the same user and client records.

`clients.json` pre-registers two clients:

| Client ID | Grant Type | PKCE | Purpose |
| --- | --- | --- | --- |
| `sample-api-dev` | `password` | No | Direct API testing via Scalar or Postman |
| `sample-blazor` | `authorization_code` | Yes (S256) | Blazor browser login |

### Bug Fixes

- Fixed a Blazor page layout issue where the navigation sidebar overlapped the main content area.
- Fixed all services to use HTTPS/encrypted ports consistently.

---

## Tests

### New Test Coverage for CoreDesign.Identity.Server

**`AuthorizeEndpointTests`** (new file)

- Login form renders on GET with no credentials.
- OIDC parameters (`client_id`, `redirect_uri`, `scope`, `state`, `nonce`, `code_challenge`, `code_challenge_method`) are embedded as hidden fields in the form.
- Valid credentials produce a redirect to the registered redirect URI with `code` and `state` query parameters.
- Invalid credentials return HTTP 401 and re-render the form with an error message.
- Missing or invalid `response_type` is rejected.
- Unregistered `client_id` is rejected.
- Unregistered `redirect_uri` is rejected.
- Missing `openid` scope is rejected.
- Missing `code_challenge` is rejected when the client has `requirePkce: true`.
- Non-S256 `code_challenge_method` is rejected.

**`TokenEndpointTests`** (expanded)

- Authorization code exchange with valid code and PKCE verifier returns tokens.
- Invalid PKCE verifier is rejected.
- Access token audience equals the API resource identifier from `IdentityOptions.Audience`.
- ID token audience equals the `client_id`.
- `nonce` from the authorization request appears in the ID token and not in the access token.
- Mismatched `redirect_uri` is rejected.
- A consumed authorization code cannot be reused.
- Missing `code` is rejected.
- Missing `code_verifier` when PKCE is required is rejected.

**`OidcDiscoveryEndpointTests`** (updated)

- `response_types_supported` contains `"code"` and does not contain `"token"`.
- `grant_types_supported` contains both `"authorization_code"` and `"password"`.
- `code_challenge_methods_supported` contains `"S256"`.

**`UserInfoEndpointTests`** (new file)

- Valid bearer token returns expected claims.
- Invalid or expired token returns HTTP 401.
- Claims mapping is validated for `sub`, `email`, `name`, and `permissions`.

---

## CoreDesign.Logging 1.0.3

New package.

`CoreDesign.Logging` provides a `DispatchProxy`-based middleware that wraps any service interface and automatically produces structured log output for every method call, return value, and exception. Service implementation classes require no changes.

### Registration

Replace the standard `AddTransient` (or `AddScoped`) call with `AddWithLogging`:

```csharp
services.AddWithLogging<IWeatherForecastService, WeatherForecastService>();
```

The DI container resolves `IWeatherForecastService` as a proxy-wrapped instance. The concrete class is unaware of the proxy.

Pass a different lifetime when needed:

```csharp
services.AddWithLogging<IMyService, MyService>(ServiceLifetime.Scoped);
```

### Log Levels

| Situation | Level |
| --- | --- |
| Method called | Information (method name and serialized parameters) |
| Method returned successfully | Information (method name and serialized return value) |
| Method returned `NotFoundMessage` or `BadRequestMessage` | Warning |
| Method threw an exception | Error (exception and method name) |

Both synchronous and `Task`/`Task<T>` methods are fully supported.

### Sensitive Data Control

Two attributes control what is written to logs for methods that handle passwords, tokens, or other sensitive information.

`[Redact]` on a parameter replaces that argument with `"[REDACTED]"` in the log output. The real value is passed to the implementation unchanged:

```csharp
public interface IAuthService
{
    Task<LoginResult> LoginAsync(string username, [Redact] string password);
}
```

`[Suppress]` on a method skips all logging for that method. No invocation, result, or exception entries are written:

```csharp
public interface ITokenService
{
    [Suppress]
    Task<string> IssueTokenAsync(string userId);
}
```

Use `[Suppress]` when the method name or parameter shape itself would be too revealing, or when call volume is high enough that per-call logging creates more noise than value.
