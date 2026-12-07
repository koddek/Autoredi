using Autoredi.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace Autoredi.Tests.Fixtures;

// ---- Self registration ----

[Autoredi(ServiceLifetime.Singleton)]
public sealed class TestSettings
{
    public string ApplicationName => "TestApp";
}

[Autoredi(ServiceLifetime.Singleton, ServiceKey = "self-keyed")]
public sealed class KeyedSelfService;

// ---- Closed interface registration, one implementation per lifetime ----

public interface ITestLogService
{
    void Log(string message);
}

[Autoredi(ServiceLifetime.Transient, typeof(ITestLogService))]
public sealed class TestLogService : ITestLogService
{
    public void Log(string message)
    {
    }
}

/// <summary>Hand-registered implementation without [Autoredi], for contract tests.</summary>
public sealed class ManualLogService : ITestLogService
{
    public void Log(string message)
    {
    }
}

public interface ITestSessionService
{
    Guid SessionId { get; }
}

[Autoredi(ServiceLifetime.Scoped, typeof(ITestSessionService))]
public sealed class TestSessionService : ITestSessionService
{
    public Guid SessionId { get; } = Guid.NewGuid();
}

// ---- Keyed interface registration ----

public interface ITestMessageSender
{
    void Send(string message);
}

[Autoredi(ServiceLifetime.Singleton, typeof(ITestMessageSender), ServiceKey = ServiceKeys.Email)]
public sealed class TestEmailSender : ITestMessageSender
{
    public void Send(string message)
    {
    }
}

[Autoredi(ServiceLifetime.Singleton, typeof(ITestMessageSender), ServiceKey = ServiceKeys.Sms)]
public sealed class TestSmsSender : ITestMessageSender
{
    public void Send(string message)
    {
    }
}

[Autoredi(ServiceLifetime.Singleton, typeof(ITestMessageSender), ServiceKey = ServiceKeys.Push)]
public sealed class TestPushSender : ITestMessageSender
{
    public void Send(string message)
    {
    }
}
