namespace Autoredi.Generators.Models;

/// <summary>
/// A diagnostic payload produced during extraction, transported as plain data so it stays
/// equatable through the incremental cache. The descriptor is a static singleton, so reference
/// equality is stable across pipeline runs. Rendered into a real diagnostic at output time.
/// </summary>
public readonly record struct DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    string Arg0,
    string Arg1 = "",
    string? FilePath = null,
    TextSpan TextSpan = default,
    LinePositionSpan LineSpan = default)
{
    public bool HasLocation => !string.IsNullOrEmpty(FilePath);

    public Location ToLocation() => HasLocation
        ? Location.Create(FilePath!, TextSpan, LineSpan)
        : Location.None;
}
