namespace Autoredi.Generators.Models;

/// <summary>
/// Mirrors Microsoft.Extensions.DependencyInjection.ServiceLifetime to avoid external dependencies.
/// </summary>
public enum ServiceLifetime
{
    Singleton = 0,
    Scoped = 1,
    Transient = 2
}
