namespace Autoredi.Generators.Models;

/// <summary>
/// Plain-data location of an attribute in source, transported as plain data so it stays
/// equatable through the incremental cache (a real <see cref="Location"/> is not).
/// </summary>
public readonly record struct SourceLocation(
    string FilePath,
    TextSpan TextSpan,
    LinePositionSpan LineSpan)
{
    public Location ToLocation() => Location.Create(FilePath, TextSpan, LineSpan);
}
