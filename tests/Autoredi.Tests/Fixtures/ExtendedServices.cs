using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Samples.Common.Interfaces;

namespace Autoredi.Tests.Fixtures;

// ---- Special characters in a keyed registration ----

public interface ISpecialKeyService
{
    string Handle();
}

[Autoredi(ServiceLifetime.Singleton, typeof(ISpecialKeyService), ServiceKey = "quote\"and\\slash")]
public sealed class SpecialKeyService : ISpecialKeyService
{
    public string Handle() => "special";
}

// ---- Keyed lifetimes ----

public interface IScopedKeyedService
{
    Guid Id { get; }
}

[Autoredi(ServiceLifetime.Scoped, typeof(IScopedKeyedService), ServiceKey = "scoped-a")]
public sealed class ScopedKeyedServiceA : IScopedKeyedService
{
    public Guid Id { get; } = Guid.NewGuid();
}

[Autoredi(ServiceLifetime.Transient, typeof(IScopedKeyedService), ServiceKey = "transient-b")]
public sealed class TransientKeyedServiceB : IScopedKeyedService
{
    public Guid Id { get; } = Guid.NewGuid();
}

// ---- Multiple non-keyed implementations of one interface ----

public interface IReportGenerator
{
    string Generate();
}

[Autoredi(ServiceLifetime.Transient, typeof(IReportGenerator))]
public sealed class PdfReportGenerator : IReportGenerator
{
    public string Generate() => "pdf";
}

[Autoredi(ServiceLifetime.Transient, typeof(IReportGenerator))]
public sealed class CsvReportGenerator : IReportGenerator
{
    public string Generate() => "csv";
}

// ---- One class, several interfaces ----

public interface IAuditTrail
{
    string Trail();
}

public interface ITelemetrySink
{
    string Signal();
}

[Autoredi(ServiceLifetime.Singleton, typeof(IAuditTrail), typeof(ITelemetrySink))]
public sealed class CompositeAuditor : IAuditTrail, ITelemetrySink
{
    public string Trail() => "trail";
    public string Signal() => "signal";
}

// ---- Interface registration is not self registration ----

public interface ISelfCheck;

[Autoredi(ServiceLifetime.Transient, typeof(ISelfCheck))]
public sealed class SelfCheckImpl : ISelfCheck;

// ---- Contract shared with another assembly (Samples.Modular.Infrastructure also
//      implements IAuditChannel), so the aggregate must keep both implementations. ----
[Autoredi(ServiceLifetime.Transient, typeof(IAuditChannel))]
public sealed class DatabaseAuditChannel : IAuditChannel
{
    public string Name => "database";
}

// ---- Open generics ----

public interface IOpenRepo<T>;

[Autoredi(ServiceLifetime.Scoped, typeof(IOpenRepo<>))]
public sealed class OpenRepo<T> : IOpenRepo<T>;

[Autoredi(ServiceLifetime.Scoped, typeof(IOpenRepo<>))]
public sealed class AuditedOpenRepo<T> : IOpenRepo<T>;

[Autoredi(ServiceLifetime.Scoped, typeof(IOpenRepo<>), ServiceKey = ServiceKeys.Email)]
public sealed class KeyedOpenRepo<T> : IOpenRepo<T>;

// ---- Constructor injection through MEDI's keyed services ----

[Autoredi]
public sealed class TestMessageController([FromKeyedServices(ServiceKeys.Sms)] ITestMessageSender sender)
{
    public ITestMessageSender Sender => sender;
}

// ---- Nested inside a static host class (generated code lives outside it) ----

public static class ControllerHost
{
    [Autoredi]
    public sealed class NestedController;
}
