namespace Autoredi.Generators.Models;

/// <summary>
/// One requested service type. <see cref="IsOpenGeneric"/> marks an open generic definition
/// (<c>typeof(IRepository&lt;&gt;)</c>): MEDI binds the implementation by positional type-parameter
/// substitution, so these entries cannot use the closed-generic <c>ServiceDescriptor</c> path.
/// </summary>
public readonly record struct ServiceTypeEntry(string Display, bool IsOpenGeneric);
