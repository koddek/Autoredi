namespace Autoredi.Generators.Models;

/// <summary>
/// One class decorated with [Autoredi]: the registrations it expands to plus any
/// extract-time validation issues. <see cref="ServiceTypes"/> empty means
/// register-the-class-as-itself. Equality is member-wise (ServiceTypes/Diagnostics are
/// equatable value wrappers), which is what the incremental pipeline caches on.
/// </summary>
public sealed record AutorediTarget(
    EquatableArray<ServiceTypeEntry> ServiceTypes,
    EquatableArray<DiagnosticInfo> Diagnostics,
    string ImplementationType,
    ServiceLifetime Lifetime,
    string? ServiceKey,
    string? Group,
    int Priority,
    string AssemblyName,
    SourceLocation? Location = null
)
{
    public bool IsValid => Diagnostics.IsEmpty;
}
