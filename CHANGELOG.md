# Changelog

All notable changes to this project will be documented in this file.

## [2.1.1] - 2026-12-24

### Fixed
- `AutorediAttribute` again carries `[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]`. The 2.1.0 attribute rewrite dropped it, so `[Autoredi]` could be applied to any target with no compile error and was silently ignored by the generator. Misuse now fails at compile time (CS0592).

## [2.1.0] - 2026-12-07

### Changed (breaking)
- **One attribute surface for service types.** `AutorediAttribute` now takes `(ServiceLifetime lifetime = Transient, params Type[] serviceTypes)`, and `ServiceKey`, `Group`, and `Priority` are named properties. The old `interfaceType` constructor parameter and the parallel `InterfaceTypes` property are gone: `[Autoredi(Scoped, typeof(IRepo), typeof(ICache), ServiceKey = "sql")]`.
- **Priority now means preference.** Descriptors are emitted in ascending priority order, so a higher priority is registered last and wins MEDI's last-registration single-service resolution. Previously the highest priority was emitted first and therefore lost a single-service conflict. Ties still break alphabetically by implementation type name.

### Fixed
- An assembly named `All` can no longer lose its assembly-wide method to a group named `AllAssembly`: the assembly method name is reserved before groups claim names.
- Group names containing C# line separators (U+2028/U+2029/U+0085) can no longer break out of the generated `///` documentation comment.
- Duplicate service types are removed by symbol identity instead of display string, which could collapse distinct types across extern aliases.
- AUTOREDI025 is only reported for executables, where the aggregator that skips the referenced assembly actually exists.
- Classes nested inside a generic type are rejected with AUTOREDI012 instead of emitting an unconstructable type reference.
- AUTOREDI010 and AUTOREDI012 messages now include the offending value or the concrete reason.

### Performance
- Generated methods skip the descriptor index entirely when the service collection is empty (the common startup path), so registration into a fresh collection allocates nothing beyond the descriptors themselves.
- The index is pre-sized from the collection count, and the assembly probe no longer walks referenced assemblies for class libraries that never emit an aggregator.

## [2.0.0] - 2026-11-16

### Changed
- **The library retargets to net11.0 only.** The netstandard2.0 and net10.0 assets are gone; Autoredi 1.0.0 remains available for consumers still on those frameworks. The analyzer stays `netstandard2.0` so Roslyn loads it in every IDE and build host.
- **Dependencies**: Microsoft.CodeAnalysis.CSharp 5.9.0 -> 5.12.0 (benchmarks, tests, generators), Microsoft.CodeAnalysis.Analyzers 5.9.0 -> 5.12.0 (generators), TUnit 1.70.1 -> 1.85.0 and Imposter 0.1.11 -> 1.0.13 (tests). MEDI 11.0.0 unchanged (net11.0 ships the abstractions in the framework).
- Benchmarks retarget to net11.0 (they were net10.0;net11.0).

### Migration notes
- This is a TFM-only breaking release: the generated registration contract and all diagnostics (including `AUTOREDI027` for open generics) are unchanged.
- Consumers on netstandard2.0/net10.0 stay on `Autoredi` 1.0.0.

## [1.0.0] - 2026-11-15

### Added
- **Open generic service registrations.** `[Autoredi(ServiceLifetime.Scoped, typeof(IRepository<>))]` on a generic implementation class emits an open generic descriptor once, and every closed construction (`IRepository<User>`, `IRepository<Order>`, ...) resolves without further configuration. The implementation's type parameters must map positionally to the service type's parameters; mismatches report the new `AUTOREDI027` (Error) and emit nothing. Keyed open generic registrations work the same way. The registration contract applies unchanged, including across assemblies.
- The package multi-targets `netstandard2.0;net10.0;net11.0`. .NET 11 is the build baseline; the analyzer stays `netstandard2.0` and now ships alone (no third-party assemblies in the package).
- An analyzer benchmark (`GeneratorBenchmarks.ColdRun`, 200 attributed classes) measures the generator's own cold-run cost; run it with `dotnet run -c Release -f net10.0 --project benchmarks/Autoredi.Benchmarks -- 6`.

### Changed
- **Flowgen was removed; the analyzer is self-contained.** The generator drove Roslyn through Flowgen, a thin wrapper used for roughly 2% of its API, and the build restored that wrapper from a private GitHub Packages feed, so every consumer, CI run, and fork pull request needed a `GH_PACKAGES_TOKEN`. The generator now targets `SyntaxProvider.ForAttributeWithMetadataName` directly and ships its own ~150-line code builder. Establishing this removes the token from every step: maintainers build and fork contributors build without any secret; the `nupkg` is 44 KB lighter; the generator no longer downloads or loads a third-party analyzer. GH_PACKAGES_TOKEN is no longer used anywhere; publishing to GitHub Packages uses the same-repo `GITHUB_TOKEN` (`packages: write`).
- **Dependencies**: `Microsoft.Extensions.DependencyInjection(.Abstractions)` 10.0.12 → 11.0.0; `Microsoft.SourceLink.GitHub` 10.0.401 → 11.0.100. `Microsoft.Extensions.DependencyInjection.Abstractions` is now referenced only where it is not in the shared framework: net11.0 ships it (NU1510), netstandard2.0/net10.0 keep the package. MEDI 11 removed no registration APIs Autoredi uses.
- **The generator pipeline uses a single attribute scan** (`node is TypeDeclarationSyntax`) instead of Flowgen's blanket predicate that inspected every syntax node, and the self-contribution probe for `AddAutorediServicesAll()` is derived from the same provider instead of a second, cruder scan of the compilation. Both fixes are free and reduce incremental build cost.
- **The generated `AutorediIndex` is now a single flat `HashSet<(Type, object?, Type?)>`** instead of one dictionary plus one hash set per service type. Same O(1)-per-descriptor check with identical semantics (same null-implementation and implementation-type rules), fewer objects per generated method call, less registration-time churn.
- **Language version is pinned explicitly** (`15`) instead of `latest`; net11.0 projects take the TFM default (C# 15). `ContinuousIntegrationBuild` and `EmbedUntrackedSources` are set for deterministic packages with correct SourceLink path mapping.
- **Output-stage diagnostics point at the offending attribute.** `AUTOREDI018` (group name sanitization) and `AUTOREDI023` (method-name collision) now carry the location of the first target in the conflicting group instead of `Location.None`.
- Benchmarks multi-target `net10.0;net11.0`. BenchmarkDotNet 0.15.8 does not recognize the .NET 11 runtime yet, so the harness runs as `net10.0` until an update lands; the net11.0 target is ready for it.

### Removed
- **`AUTOREDI026` is gone**; open generic service registrations are supported (see above). Migrate: nothing to do for closed registrations; if you relied on the error as a signal, the new behaviour registers your open generic family or reports `AUTOREDI027` with the positional-mapping rule.
- Flowgen and `$(FlowgenVersion)` (project properties, CI steps, the GitHub Packages auth probe, `analyzers/dotnet/cs/Flowgen.dll` in the package, and the generator's `using` directives for it).
- `AnalyzerReleaseTracking`: the analyzer is not a shipped API contract and has no release-tracking files; `RS2008` stays suppressed and the flag is gone.

### Migration notes
- This is the first `1.0.0` release: .NET 11 upgrade, self-contained analyzer, and open generics, all landing as one release. `AUTOREDI026` removal is the only diagnostic-behaviour change for consumers upgrading from 0.7.0.
- Publishing is tag-gated now: no job runs on `main` or on pull requests, so branch pushes spend no Actions minutes. A tag `v1.0.0` (matching `<Version>`) builds the library, verifies the tag, packs, pushes to GitHub Packages, and creates the GitHub Release.
- The `nupkg` dependency floor is unchanged for `netstandard2.0`/`net10.0` targets (MEDI 11 keeps those assets), so consumers on MEDI 10.x float to MEDI 11 `Abstractions` on restore; MEDI 11 removed no registration APIs Autoredi uses. `net11.0` consumers need no MEDI package at all, because the abstractions ship in the .NET 11 shared framework.

## [0.7.0] - 2026-11-09

### Added
- **`AddAutorediServicesAll()` now covers the complete referenced closure.** It registers the current assembly plus every referenced package or project (direct and transitive) that contributes Autoredi registrations. Previously only the calling assembly and its direct references contributed; deeper graphs were silently incomplete.
- **New diagnostics**: `AUTOREDI024` (Error) reports an interface that cannot be referenced from generated code (file-local, private, or nested inside an invisible type) instead of emitting broken code; `AUTOREDI025` (Warning) reports a referenced assembly whose generated marker class exists but has no compatible `AddAutorediServices{Assembly}(IServiceCollection)` method (that assembly is skipped); `AUTOREDI026` (Error) reports an open generic service type (`typeof(IFoo<>)`), which is unsupported.
- Generated methods now throw `ArgumentNullException` when passed a null `IServiceCollection` instead of failing later inside MEDI.

### Changed
- **Registration order in `AddAutorediServicesAll()`**: referenced contributors register in ordinal alphabetical order (unchanged), and the calling executable now registers **last**, so its own services win single-service resolution. Previously the calling assembly registered first and any library in the closure silently won conflicts. The inter-library order is arbitrary (metadata does not record dependency direction, and unused references are elided), so conflicts between libraries remain arbitrary; use keyed registrations when selection must be explicit.
- **Generated namespaces for assembly names with non-identifier characters are now injective** and losslessly escaped: `_` becomes `__` and every other non-identifier character becomes `_uXXXX_` (lowercase hex); an empty segment becomes `_empty`. `Lib-One` now generates `namespace Lib_u002d_One.Autoredi`, which can no longer collide with `LibOne`, fixing CS0433 for such pairs. Assembly names with only letters, digits, dots, and underscores (the vast majority) are unaffected.
- **Whitespace-only `group` names** (e.g. `" "`) are treated as no group and register as ungrouped services. Previously they were grouped under a sanitized `AddAutorediServicesDefault` method with a warning.
- Built artifact namespace encoding also tightens `SyntaxFacts` validity (keywords gain a `_` prefix as before).
- `GetSyntax()` calls in diagnostics creation now carry the cancellation token; generated methods throw on null service collections.

### Fixed
- **CS0433 across sibling assemblies**: two assemblies whose sanitized namespaces collided (e.g. `Lib-One` and `LibOne`) both emitted `<namespace>.Autoredi.AutorediServiceCollectionExtensions`, producing ambiguous-type errors for any consumer referencing both, with no Autoredi diagnostic. The injective encoding eliminates the class of collision; the aggregator additionally emits nothing that reference is not mergeable with.
- **Generated code referenced types it could not see**: an interface that is file-local, private, or nested inside an invisible type passed validation (`AllInterfaces` matched) and the generated file failed with CS0122/CS0246 far from the cause. `AUTOREDI024` reports this at the attribute site.
- **`AddAutorediServicesAll()` could emit calls to methods that do not exist** when a referenced assembly contained a type with the generated class name but no compatible method (CS0117), or when the marker was found but the method missing. The probe now verifies the method signature and skips the assembly with `AUTOREDI025`.
- **O(n²) descriptor scan per entry** in interface registrations is now an O(1)-per-descriptor hash-set lookup (`AutorediIndex`), built once per generated method invocation.
- The aggregator emitted `TryAddEnumerable` in its XML documentation although the actual mechanism is the descriptor-guarded `TryAddAutorediDescriptor`; stale wording in shipped docs corrected.
- `AUTOREDI026` open-generic diagnoses replace a misleading `AUTOREDI007` ("does not implement") for `typeof(IFoo<>)`.
- ASCII sanitization of astral-plane letters (they were split by UTF-16 code units and dropped); `ToIdentifierFragment`/`ToNamespaceSegment` now iterate code unit pairs correctly.
- The "current assembly contributes" probe for `AddAutorediServicesAll()` no longer walks every type and attribute in the compilation on each edit; a syntax-level attribute predicate (cheap, incremental) decides instead.

## [0.6.0] - 2026-09-27

### Added
- **The package multi-targets `netstandard2.0` and `net10.0`.** Previously only `lib/net10.0` shipped, so any project targeting net8.0, net9.0, or an older class library TFM failed to restore with NU1202. The attribute has no runtime dependencies beyond MEDI abstractions, so the extra target costs nothing. `scripts/verify-package-smoke.mjs` now restores and runs a real net8.0 consumer to prove it.
- **`AUTOREDI001` build error** when `dotnet pack` runs without `Autoredi.snk`, so an unsigned package can never reach a feed.
- **Pull request CI.** Previously only pushes to `main` were verified, so a pull request could sit broken. Both verification scripts and an artifact check now run on pull requests too.

### Fixed
- **Interface implementations contributed by different assemblies are no longer dropped.** Interface multiplicity was counted per assembly at generation time, so a second assembly's registration of the same interface used `TryAdd` against an already-registered service type and became a no-op. `AddAutorediServicesAll()` silently lost every implementation except the first assembly's. Interface registrations now go through a generated `TryAddAutorediDescriptor` helper that keeps every distinct implementation type, so `IEnumerable<IFoo>` resolves the full set across the whole reference graph.
- **A hand-written instance or factory registration still wins over a generated one.** The fix above would otherwise have let a generated descriptor outrank `services.AddSingleton<IFoo>(myFake)`, because a `TryAddEnumerable` only recognises duplicates by implementation type. The helper distinguishes the two cases: no implementation type means a human decided what resolves, so the generated descriptor is skipped.
- **Building no longer requires the strong-name key.** `Directory.Build.props` gated signing on `$(IsTestProject)`, which nothing ever set, so every project was signed and a contributor without the gitignored key hit `CS7027`. Signing is now conditional on the key file existing, and packing is a separate, explicit step.
- **CI no longer packs a project that produces nothing.** `Autoredi.Generators.csproj` is `IsPackable=false`, so its `dotnet pack` step always emitted no package while looking like it did work.

### Changed
- `NoWarn CS1591` is no longer applied repository-wide. XML documentation is now generated (and CS1591 enforced) only for the packable library, so missing public API docs fail the build; the analyzer, samples, tests, and benchmarks opt out explicitly.
- Dependency versions are declared once in `Directory.Build.props` and `$(FlowgenVersion)` replaces the repeated literal Flowgen pin. Twelve projects previously repeated the MEDI and SourceLink versions as no-op `Update` items, which made every dependency bump a twelve-file edit. `scripts/verify-stabilization.mjs` now checks that consistency instead of hardcoding version numbers, so a legitimate bump no longer fails the verifier.
- Interface registrations are emitted as `TryAddAutorediDescriptor(services, ServiceDescriptor.X<I, Impl>())` instead of a bare `TryAdd` or `TryAddEnumerable`. Generated output and the XML docs on every generated method were updated to describe the rule.
- TUnit updated to 1.70.1.
- Flowgen updated to 0.12.0. No code changes were required: 0.12.0 removed `context.Flow()`, the `Flow.Create(context)` overload, `AttributeContext.Symbol`, and the never-reported `FlowgenDiagnostics` descriptors, none of which this generator used. `$(FlowgenVersion)` in `Directory.Build.props` drives the version, and the package smoke test confirms the packed analyzer payload really is the pinned version.

### Removed
- `tests/Autoredi.Tests/Diagnostics/ValidationTests.cs`: it held no diagnostic tests, and its assertions were either tautologies (`IsNotNull()` on a freshly constructed `ServiceCollection`) or exact duplicates of tests in `Core/`, `Features/`, and `Integration/`. The one distinct assertion moved to `RegistrationSemanticsTests`.
- Stale agent working notes (`codex-plan.md`, `plans/`) that the repository's own `.gitignore` already listed as unwanted and that had all been implemented.

## [0.5.3] - 2026-09-24

### Changed
- Updated Flowgen to 0.11.0 and migrated the generator to its current pipeline API.
- Updated direct MEDI, SourceLink, and TUnit dependencies; pinned Imposter.
- Aligned CI with the .NET 10 solution and added test/sample verification.
- Hardened generated namespaces, XML documentation, interface multiplicity, and invalid implementation diagnostics.
- Clarified TryAdd, priority, and cross-assembly registration behavior in the consumer documentation.

## [0.5.2] - 2026-09-01

### Changed
- Intermediate release: dependency refresh and groundwork for the Flowgen pipeline migration completed in 0.5.3.

## [0.5.1] - 2026-08-25

### Changed
- Bump dependencies to latest patch releases.

## [0.5.0] - 2026-08-25

### Added
- **Agent skill ships in the package**: `skills/Autoredi/SKILL.md` inside the nupkg gives AI coding agents (opencode, Claude Code, etc.) usage guidance; discoverable at `~/.nuget/packages/autoredi/<version>/skills/Autoredi/SKILL.md`.
- **Full XML documentation**: `AutorediAttribute` and every generated extension method now carry complete `<summary>`/`<remarks>`/`<example>` docs, visible through IntelliSense and doc generators.
- **Multi-interface registration**: `[Autoredi(..., InterfaceTypes = [typeof(A), typeof(B)])]` emits one descriptor per interface. Explicit interface list means interfaces-only (no self registration), matching the single `interfaceType` contract.
- **Compile-time diagnostics** (generator now validates instead of emitting broken code):
    - AUTOREDI007 error: decorated class does not implement the requested interface.
    - AUTOREDI010 error: invalid ServiceLifetime value.
    - AUTOREDI011 error: requested service type is not an interface.
    - AUTOREDI018 warning: group name is not a valid C# identifier; method is generated from a sanitized fragment (`"my-group"` → `AddAutorediServicesMyGroup`).
    - AUTOREDI023 error: two generated methods would share one name (group named "All", group fragment equal to the assembly fragment, or duplicate fragments); the later registration set is skipped.

### Changed
- **TryAdd semantics**: generated methods use `TryAdd*` / `TryAddEnumerable(ServiceDescriptor.*)` instead of `Add*`.
    - Calling a generated method twice no longer duplicates descriptors.
    - Generated registrations fill gaps and never override services registered manually before the call (previously last-wins).
    - Multiple implementations of the same unkeyed interface keep coexisting (`IEnumerable<T>` resolution unchanged) because interface registrations use `TryAddEnumerable`, which matches on service type + implementation type.
- Generator performance: referenced-assembly discovery probes each reference's generated marker type instead of walking every type of every referenced assembly on each compilation update.
- Pinned `Microsoft.Extensions.DependencyInjection(.Abstractions)` to 10.0.2 in `Directory.Build.props` (was floating `Version="*"`).

### Fixed
- Service keys containing quotes or backslashes no longer produce uncompilable code (keys are emitted as properly escaped literals).
- Group names that are not valid identifiers no longer break the build; they are sanitized with a naming warning.
- README removed an incorrect claim that group methods automatically include same-group services from referenced assemblies; group methods are per-assembly. Use `AddAutorediServicesAll()` for cross-assembly registration, or call referenced assemblies' generated classes directly (see the modular sample).
- Restored `Samples.Modular.App` (referenced by the solution but missing from disk); samples now use local project references instead of a stale published package version.

## [0.4.11] - 2026-03-06

### Fixed
- Stopped shipping `Microsoft.Extensions.DependencyInjection.Abstractions.dll` inside the NuGet `analyzers/dotnet/cs` folder.
- Trimmed package dependencies so the main library only depends on `Microsoft.Extensions.DependencyInjection.Abstractions`.

## [0.2.0] - 2026-01-28

### Added
- **Group Property**: Organize services into logical groups with selective registration.
    - `AddAutorediServices()` registers only the default (ungrouped) services.
    - New group-specific methods: `AddAutorediServicesFirebase()`, `AddAutorediServicesAccount()`, etc.
    - `AddAutorediServices{AssemblyName}()` registers every service that assembly contributes (e.g., `Samples.Modular.App` becomes `AddAutorediServicesSamplesModularApp`).
    - `AddAutorediServicesAll()` registers services from this assembly and any referenced assemblies that define Autoredi registrations.
  - Global aggregation: Group methods automatically include services from the same group in referenced assemblies.
- **Priority Property**: Control registration order within groups using `priority` (int).
  - Higher values are registered first (e.g., 100 before 0).
  - Default priority is 0.
  - Useful for controlling service registration order for decorators or overrides.
- **Modular Sample**: Added `Samples.Modular` demonstrating cross-assembly grouping and priority.
- **Performance Benchmarks**: Added `GroupingBenchmarks` to measure selective registration overhead.
  - Selective registration is faster than full registration for large containers.
  - Priority sorting adds zero runtime overhead (pre-sorted in generated code).

### Changed
- `AutorediAttribute` now accepts optional `group` and `priority` parameters.
- Generated extension methods now include group-specific registration methods.
- Version bumped to 0.2.0.

### Backward Compatibility
- ✅ All existing code continues to work without changes.
- ✅ New parameters are optional with sensible defaults.
- ✅ `AddAutorediServices()` behavior remains unchanged (registers all services).
