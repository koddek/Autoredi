# Autoredi (Auto Register Dependency Injection)

[![Build Status](https://github.com/koddek/Autoredi/actions/workflows/build-publish-nuget.yml/badge.svg)](https://github.com/koddek/Autoredi/actions/workflows/build-publish-nuget.yml)
[![NuGet Version](https://img.shields.io/nuget/v/Autoredi)](https://www.nuget.org/packages/Autoredi/)
[![GitHub Package Downloads](https://img.shields.io/badge/downloads-0-blue?logo=github)](https://nuget.pkg.github.com/koddek/index.json)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

Autoredi is a powerful source generator for .NET that simplifies dependency injection (DI) by automatically registering services in your Microsoft.Extensions.DependencyInjection container. With the `[Autoredi]` attribute, you can declaratively configure services with lifetimes, interfaces, keys, and open generic families, reducing boilerplate and enhancing maintainability. Whether you're registering simple concrete classes, single interface implementations, or complex keyed services, Autoredi streamlines your DI setup.

Autoredi is on [nuget.org](https://www.nuget.org/packages/Autoredi/), so `dotnet restore` and the IDE package manager find and update it automatically. A copy is also published to GitHub Packages for the release pipeline.

## Table of Contents

- [Installation](#installation)
- [Usage](#usage)
  - [Attribute surface](#attribute-surface)
  - [Simple: Registering a Concrete Service](#simple-registering-a-concrete-service)
  - [Intermediate: Single Interface Implementation](#intermediate-single-interface-implementation)
  - [Advanced: Keyed Services for Multiple Implementations](#advanced-keyed-services-for-multiple-implementations)
  - [Complex: Controllers and Dynamic Resolution](#complex-controllers-and-dynamic-resolution)
  - [Registration contract](#registration-contract)
- [Grouped Registration](#grouped-registration)
  - [Priority Ordering](#priority-ordering)
  - [Multiple Interfaces](#multiple-interfaces)
  - [Open Generic Registrations](#open-generic-registrations)
- [Generated API Reference](#generated-api-reference)
- [Compile-Time Diagnostics](#compile-time-diagnostics)
- [Agent Guidance](#agent-guidance)
- [Contributing](#contributing)
- [License](#license)

## Installation

To use Autoredi, install the main package (the source generator ships inside it) and the MEDI implementation used by your application:

```bash
dotnet add package Autoredi
dotnet add package Microsoft.Extensions.DependencyInjection
```

Autoredi references `Microsoft.Extensions.DependencyInjection.Abstractions` for its generated API. The full `Microsoft.Extensions.DependencyInjection` package supplies `ServiceCollection` and `BuildServiceProvider` in application and sample hosts.

From 2.0.0 the package targets `net11.0` only: the MEDI abstractions ship in the .NET 11 shared framework, so consumers need no MEDI package at all. Consumers on `netstandard2.0` or `net10.0` should stay on `Autoredi` 1.0.0. The analyzer itself is `netstandard2.0` and self-contained, so the generator runs in every supported SDK and IDE host.

## Usage

Autoredi makes dependency injection effortless by generating DI registration code based on the `[Autoredi]` attribute. Let’s explore how to use Autoredi through a story that starts with a simple configuration service and evolves into a sophisticated notification system with controllers and dynamic service resolution.

**Registration contract:** generated registrations never replace an existing descriptor, and calling a generated method twice is safe. Self-registrations use `TryAddSingleton<T>()` / `TryAddScoped<T>()` / `TryAddTransient<T>()`. Interface registrations follow one rule, spelled out in [Registration contract](#registration-contract). MEDI resolves a single service using its normal last-registration behavior, so use keyed services when selection must be explicit.

### Attribute surface

```csharp
[Autoredi]                                              // register the class as itself
[Autoredi(ServiceLifetime.Singleton)]                    // self, singleton
[Autoredi(ServiceLifetime.Scoped, typeof(IRepo))]        // one interface
[Autoredi(ServiceLifetime.Scoped, typeof(IRepo), typeof(ICache))] // several interfaces
[Autoredi(ServiceLifetime.Scoped, typeof(IRepo),
    ServiceKey = "sql", Group = "Storage", Priority = 10)] // named options
```

Service types are always positional constructor arguments (a `params Type[]`). `ServiceKey`, `Group`, and `Priority` are named properties. An empty service-type list means the class registers as itself.

### Registration contract

Every generated method fills gaps and never replaces what is already there. For self-registrations that is plain `TryAdd<T>()`. When the collection is empty at the start of the call, the generated code appends descriptors directly instead (a `TryAdd` against an empty collection is the same thing), so the common startup path allocates exactly the descriptors and nothing else. For an interface registration the generated code builds a hash index of the existing descriptors once per method call (skipped entirely when the collection is empty), then checks each descriptor in O(1):

| Already registered for that service type + key | Generated registration |
|---|---|
| Nothing | Added |
| The same implementation type (a previous generated call, or your own `Add<IFoo, Foo>()`) | Skipped — no duplicate |
| A different implementation type (yours or another assembly's) | Added — every implementation stays resolvable through `IEnumerable<IFoo>` |
| An instance or factory registration (no implementation type) | Skipped — your registration keeps winning |

Two consequences worth knowing:

- **All implementations survive, including across assemblies.** Interface multiplicity is a per-assembly decision at generation time, so this runtime rule is what keeps an implementation contributed by a referenced assembly from being dropped as a duplicate. `AddAutorediServicesAll()` therefore resolves every `IEnumerable<IFoo>` across the whole graph.
- **Registering an instance or factory first always wins.** That is the common test-seam and override pattern: `services.AddSingleton<IFoo>(myFake); services.AddAutorediServices();` keeps `myFake` as the resolved `IFoo`.

### Simple: Registering a Concrete Service

Imagine you’re building a console application and need to manage basic configuration settings, like the application’s name. With Autoredi, you can register a concrete service without an interface by decorating the class with `[Autoredi]`.

```csharp
using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Autoredi;

[Autoredi(ServiceLifetime.Singleton)]
public class AppConfig
{
    public string AppName => "MyConsoleApp";
}

class Program
{
    static void Main(string[] args)
    {
        var services = new ServiceCollection();
        services.AddAutorediServices(); // Generated extension method
        var serviceProvider = services.BuildServiceProvider();

        var config = serviceProvider.GetRequiredService<AppConfig>();
        Console.WriteLine($"Application Name: {config.AppName}");
    }
}
```

**Output**:
```
Application Name: MyConsoleApp
```

Here, the `[Autoredi(ServiceLifetime.Singleton)]` attribute tells Autoredi to register `AppConfig` as a singleton. The generated `AddAutorediServices` method emits a `TryAddSingleton<AppConfig>()` registration, so you can resolve `AppConfig` directly from the service provider.

### Intermediate: Single Interface Implementation

As your application grows, you decide to add logging functionality. You define an `ILogger` interface and implement it with `ConsoleLogger`. Autoredi makes it easy to register this implementation.

```csharp
using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Autoredi;

public interface ILogger
{
    void Log(string message);
}

[Autoredi(ServiceLifetime.Transient, typeof(ILogger))]
public class ConsoleLogger : ILogger
{
    public void Log(string message)
    {
        Console.WriteLine($"[LOG]: {message}");
    }
}

class Program
{
    static void Main(string[] args)
    {
        var services = new ServiceCollection();
        services.AddAutorediServices();
        var serviceProvider = services.BuildServiceProvider();

        var logger = serviceProvider.GetRequiredService<ILogger>();
        logger.Log("Application started successfully.");
    }
}
```

**Output**:
```
[LOG]: Application started successfully.
```

The `[Autoredi(ServiceLifetime.Transient, typeof(ILogger))]` attribute registers `ConsoleLogger` as a transient implementation of `ILogger`. Autoredi generates `TryAddAutorediDescriptor(services, autorediIndex, ServiceDescriptor.Transient<ILogger, ConsoleLogger>())`, which adds the descriptor unless you already registered that exact implementation or registered an instance/factory for `ILogger` yourself.

### Advanced: Keyed Services for Multiple Implementations

Your application now needs to send notifications via email and SMS, both implementing the same `INotificationService` interface. Autoredi supports keyed services to distinguish multiple implementations.

```csharp
using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Autoredi;

public static class Keys
{
    public const string Email = "email";
    public const string SMS = "sms";
}

public interface INotificationService
{
    void Send(string message);
}

[Autoredi(ServiceLifetime.Singleton, typeof(INotificationService), ServiceKey = Keys.Email)]
public class EmailNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"[EMAIL]: Sending '{message}' via Email.");
    }
}

[Autoredi(ServiceLifetime.Singleton, typeof(INotificationService), ServiceKey = Keys.SMS)]
public class SmsNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"[SMS]: Sending '{message}' via SMS.");
    }
}

class Program
{
    static void Main(string[] args)
    {
        var services = new ServiceCollection();
        services.AddAutorediServices();
        var serviceProvider = services.BuildServiceProvider();

        var emailService = serviceProvider.GetKeyedService<INotificationService>(Keys.Email);
        var smsService = serviceProvider.GetKeyedService<INotificationService>(Keys.SMS);

        emailService.Send("Hello AOL!!");
        smsService.Send("Hello Moto!!");
    }
}
```

**Output**:
```
[EMAIL]: Sending 'Hello AOL!!' via Email.
[SMS]: Sending 'Hello Moto!!' via SMS.
```

By specifying service keys (`"email"` and `"sms"`), Autoredi emits keyed descriptors through the same registration contract. Resolve them with `GetKeyedService` to select an implementation explicitly.

### Complex: Controllers and Dynamic Resolution

Now, you want to orchestrate notifications through controllers and dynamically select services at runtime. Autoredi supports advanced scenarios like keyed service injection in constructors and factory-based resolution.

```csharp
using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Autoredi;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class Keys
{
    public const string Email = "email";
    public const string SMS = "sms";
}

public interface INotificationService
{
    void Send(string message);
}

[Autoredi(ServiceLifetime.Singleton, typeof(INotificationService), ServiceKey = Keys.Email)]
public class EmailNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"[EMAIL]: Sending '{message}' via Email.");
    }
}

[Autoredi(ServiceLifetime.Singleton, typeof(INotificationService), ServiceKey = Keys.SMS)]
public class SmsNotificationService : INotificationService
{
    public void Send(string message)
    {
        Console.WriteLine($"[SMS]: Sending '{message}' via SMS.");
    }
}

public static class Controllers
{
    [Autoredi]
    public class MyController
    {
        private readonly INotificationService _greeting;

        public MyController([FromKeyedServices(Keys.SMS)] INotificationService greeting)
        {
            _greeting = greeting;
        }

        public void SayHello(string message)
        {
            _greeting.Send(message);
        }
    }

    [Autoredi]
    public class GreetingManager
    {
        private readonly Func<string, INotificationService> _resolver;

        public GreetingManager(Func<string, INotificationService> resolver)
        {
            _resolver = resolver;
        }

        public void Greet(string key, string name)
        {
            var service = _resolver(key) ?? throw new InvalidOperationException("Unsupported key.");
            service.Send(name);
        }
    }
}

class Program
{
    static void Main(string[] args)
    {
        var services = new ServiceCollection();
        services.AddAutorediServices();
        services.AddSingleton<Func<string, INotificationService>>(sp => key =>
            sp.GetKeyedService<INotificationService>(key));
        var serviceProvider = services.BuildServiceProvider();

        var controller = serviceProvider.GetRequiredService<Controllers.MyController>();
        controller.SayHello("Hello Controller!");

        var manager = serviceProvider.GetRequiredService<Controllers.GreetingManager>();
        manager.Greet(Keys.SMS, "Hello Manager!");
    }
}
```

**Output**:
```
[SMS]: Sending 'Hello Controller!' via SMS.
[SMS]: Sending 'Hello Manager!' via SMS.
```

In this scenario:
- `MyController` uses `[Autoredi]` to register itself and injects a keyed `INotificationService` (SMS) via `[FromKeyedServices("sms")]`.
- `GreetingManager` dynamically resolves `INotificationService` instances using a `Func<string, INotificationService>` factory, registered manually to map keys to services.
- Autoredi emits registration-contract registrations for `MyController` and `GreetingManager`, integrating with the keyed services without replacing existing descriptors.

This demonstrates Autoredi’s flexibility in handling complex DI scenarios, from constructor injection to runtime service selection.

### Grouped Registration

For large applications, you can organize services into named groups for selective registration. This is useful for modularizing your DI setup or conditionally registering sets of services.

```csharp
// Group: "Firebase"
[Autoredi(ServiceLifetime.Singleton, Group = "Firebase")]
public class FirebaseConfig { }

[Autoredi(ServiceLifetime.Transient, Group = "Firebase")]
public class FirebaseRepository { }

// Group: "Account"
[Autoredi(ServiceLifetime.Scoped, Group = "Account")]
public class AccountService { }

// No Group (Default)
[Autoredi(ServiceLifetime.Transient)]
public class GlobalService { }
```

**Usage:**

```csharp
var services = new ServiceCollection();

// Option 1: Register the default (ungrouped) services for this assembly
services.AddAutorediServices();

// Option 2: Selective registration (per assembly, per group)
services.AddAutorediServicesFirebase(); // Registers only this assembly's Firebase group
services.AddAutorediServicesAccount();  // Registers only this assembly's Account group

// Option 3: Register every service emitted from this assembly
services.AddAutorediServicesSamplesModularApp();

// Option 4: Register everything: this assembly plus every referenced assembly (direct and transitive) that contributes Autoredi registrations
services.AddAutorediServicesAll();
```

There are two ways to register, by design:

- **One assembly at a time.** `AddAutorediServices()` registers this assembly's ungrouped services; `AddAutorediServices{Group}()` registers that group for this assembly only; `AddAutorediServices{AssemblyName}()` registers every group and keyed registration that assembly contributes. Import `<TheirAssembly>.Autoredi` and call it.
- **The whole thing in one call.** `AddAutorediServicesAll()` (executables only) registers this assembly plus the complete referenced closure: every package and project you reference, transitively down to the last one, that contributes Autoredi registrations.

`AddAutorediServices` handles the ungrouped services of this assembly, while `AddAutorediServices{AssemblyName}` registers every group that assembly contributes.

*Note: group methods are **per-assembly**. A group method generated in your app only knows the app's own registrations; a library contributes its groups through its own generated class. Referenced contributors register in ordinal alphabetical order; the calling assembly registers last so its own registrations win single-service resolution. For inter-library overlap, selection follows the same order; use keyed registrations when selection must be explicit. If you import two libraries' `Autoredi` namespaces and both generate an identically named method, alias one class as in the example below to avoid CS0121:*

```csharp
using InfrastructureAutoredi = Samples.Modular.Infrastructure.Autoredi.AutorediServiceCollectionExtensions;

services.AddAutorediServices();                       // app defaults
InfrastructureAutoredi.AddAutorediServicesStorage(services); // one group from a library
```

See `samples/Samples.Modular.App` for a complete cross-project example. When two assemblies each contribute an implementation of the same interface, the [registration contract](#registration-contract) keeps both, so `IEnumerable<IFoo>` resolves the full set after `AddAutorediServicesAll()`.

**Group naming rules:** group names become part of the generated method name (`"Firebase"` → `AddAutorediServicesFirebase`). Names that are not valid C# identifiers are sanitized with a naming warning (`AUTOREDI018`), and names that would collide with another generated method — including `"All"` and the assembly fragment — are reported as errors (`AUTOREDI023`) and skipped. An assembly whose fragment is `All` uses the fallback `AddAutorediServicesAllAssembly` method so the cross-assembly aggregator remains callable.

### Priority Ordering

You can control the order in which services are registered within their groups using the `Priority` property. Higher values are registered later.

```csharp
// Priority 100: registered last, so it wins single-service resolution
[Autoredi(ServiceLifetime.Singleton, Priority = 100)]
public class FirstService { }

// Priority 50: registered second
[Autoredi(ServiceLifetime.Singleton, Priority = 50)]
public class SecondService { }

// Default priority (0): registered first (alphabetical among equals)
[Autoredi(ServiceLifetime.Singleton)]
public class LastService { }
```

Priorities are scoped to the selected registration method. The generated descriptor order is ascending priority, with alphabetical type-name tie-breaking. That matches MEDI: the last matching descriptor wins single-service resolution, so the highest priority is the one MEDI returns, and `IEnumerable<T>` yields lowest-to-highest. Keyed registrations remain the way to select an implementation explicitly.

### Multiple Interfaces

One attribute can register a class against several interfaces by passing more than one service type. No self-registration is emitted when service types are present:

```csharp
[Autoredi(ServiceLifetime.Scoped, typeof(IRepo), typeof(ICache))]
public class RedisStore : IRepo, ICache { }
```

Generates one descriptor per unique interface, following the [registration contract](#registration-contract):

```csharp
// emitted for a class registered as both IRepo and ICache
TryAddAutorediDescriptor(services, autorediIndex, ServiceDescriptor.Scoped<IRepo, RedisStore>());
TryAddAutorediDescriptor(services, autorediIndex, ServiceDescriptor.Scoped<ICache, RedisStore>());
```

Each generated method that registers interfaces builds an `AutorediIndex` (a `HashSet`-keyed lookup of the descriptors already present) when it runs, so interface registrations stay O(1) each instead of rescanning the services list. When the collection is empty, the index is skipped entirely and descriptors are added directly, so the common startup path allocates nothing extra.

Each entry must be an interface implemented by the decorated class; otherwise the generator reports an error at compile time instead of producing broken code. The decorated class must also be non-static, non-abstract, non-generic, and have a public constructor (unless it registers open generic service types, see below).

### Open Generic Registrations

One attribute can register a generic implementation against a generic interface family. Use `typeof(IFoo<>)` and the generator emits an open generic descriptor for every construction of the interface:

```csharp
[Autoredi(ServiceLifetime.Scoped, typeof(IRepository<>))]
public sealed class SqlRepository<T> : IRepository<T> { }
```

Emitted once, consumed for any closed construction:

```csharp
// emitted for the class above
TryAddAutorediDescriptor(services, autorediIndex,
    ServiceDescriptor.Scoped(typeof(global::MyApp.IRepository<>), typeof(global::MyApp.SqlRepository<>)));
```

Resolving `IRepository<User>`, `IRepository<Order>`, ... then works with no extra configuration, and `IEnumerable<IRepository<User>>` resolves every implementation. The [registration contract](#registration-contract) applies exactly as it does for closed registrations: no duplicates on a repeat call, every implementation kept, instance and factory registrations you write yourself win.

Rules:

- The implementation must be a generic class whose type parameters **map positionally** to the interface's type parameters (`class Repo<A, B> : IRepo<A, B>` works; `class Repo<A, B> : IRepo<B, A>` does not). Otherwise the generator reports `AUTOREDI027` and emits no registration.
- Every requested service type must be an open generic definition (`typeof(IRepo<>)`). Mixing an open generic with a closed entry on the same generic class reports `AUTOREDI012`, because a closed descriptor cannot be expressed for an open implementation.
- Keyed open generics work the same way: `[Autoredi(ServiceLifetime.Scoped, typeof(IRepository<>), "sql")]` emits `ServiceDescriptor.KeyedScoped(typeof(...), "sql", typeof(...))`.
- Nothing is registered for a partially matching implementation; the whole decorated class is all-or-nothing when a request fails validation.

## Generated API Reference

For an assembly named `MyApp`, the generator emits:

```csharp
namespace MyApp.Autoredi;

public static partial class AutorediServiceCollectionExtensions
{
    public static IServiceCollection AddAutorediServices(this IServiceCollection services);
    public static IServiceCollection AddAutorediServices{Group}(this IServiceCollection services);   // per group
    public static IServiceCollection AddAutorediServicesMyApp(this IServiceCollection services);      // all groups of this assembly
    // Executables additionally emit:
    public static IServiceCollection AddAutorediServicesAll(this IServiceCollection services);
}
```

Every method returns the same `IServiceCollection` for chaining and carries full XML documentation (visible via IntelliSense). Remember the `using MyApp.Autoredi;`.

## Compile-Time Diagnostics

The generator validates attribute usage instead of emitting broken code:

| Id | Severity | Meaning | Fix |
|---|---|---|---|
| AUTOREDI007 | Error | Class does not implement the requested interface | Implement it or remove that service type |
| AUTOREDI010 | Error | Invalid `ServiceLifetime` value | Use Singleton (0), Scoped (1), or Transient (2) |
| AUTOREDI011 | Error | Requested service type is not an interface (or null) | Pass an interface type |
| AUTOREDI012 | Error | Decorated implementation type cannot be registered by MEDI | Use a concrete class with a public constructor, or a generic class with positionally mapped type parameters and only open generic requests |
| AUTOREDI018 | Warning | Group name contains characters that require identifier sanitization | None required; method generated from sanitized name (`"my-group"` → `AddAutorediServicesMyGroup`) |
| AUTOREDI023 | Error | Generated method name collision (`"All"` reserved, group vs assembly fragment, duplicate fragments) | Rename one side; colliding registrations are skipped until resolved |
| AUTOREDI024 | Error | Service interface is not accessible from generated code (file-local, private, or nested inside an invisible type) | Make the interface public or internal at namespace level |
| AUTOREDI025 | Warning | Referenced assembly has a generated-marker-class name but no compatible `AddAutorediServices{Assembly}(IServiceCollection)` method; it is skipped | Call the assembly's own registration methods, or upgrade that assembly to an Autoredi that emits the assembly-wide method |
| AUTOREDI027 | Error | The implementation's type parameters do not map positionally to the requested open generic service type (arity or order mismatch) | Use a generic class whose type parameters match the interface's positionally |

There is one build-time error outside the generator:

| Code | Meaning | Fix |
|---|---|---|
| AUTOREDI001 | `dotnet pack` ran without `Autoredi.snk` next to `Directory.Build.props`, which would publish an unsigned package | Restore the strong-name key, or set `SignAssembly=false` deliberately. A plain `dotnet build` never needs the key. |

## Agent Guidance

Autoredi ships with a coding-agent skill inside the NuGet package. After installing the package, point your agent at:

```
~/.nuget/packages/autoredi/<version>/skills/Autoredi/SKILL.md
```

It covers the attribute surface, generated-method map, registration contract, diagnostics table, and common pitfalls in a form optimized for AI coding assistants (opencode/Claude Code style SKILL.md frontmatter).

## Contributing

Contributions are welcome! To get started:
1. Fork the repository.
2. Create a feature branch (`git checkout -b feature/YourFeature`).
3. Commit your changes (`git commit -m 'Add YourFeature'`).
4. Push to the branch (`git push origin feature/YourFeature`).
5. Open a pull request.

Please include tests for new features and follow the existing coding style. Report issues or suggest enhancements via the [issue tracker](https://github.com/koddek/Autoredi/issues).

## License

Autoredi is licensed under the [MIT License](LICENSE). See the LICENSE file for details.
