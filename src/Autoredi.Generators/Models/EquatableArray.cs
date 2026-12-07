namespace Autoredi.Generators.Models;

/// <summary>
/// Immutable, value-comparable wrapper over <see cref="ImmutableArray{T}"/> so models survive
/// the incremental pipeline cache without reference-equality false misses.
/// </summary>
public readonly struct EquatableArray<T>(ImmutableArray<T> values) : IEquatable<EquatableArray<T>>
    where T : IEquatable<T>
{
    public static readonly EquatableArray<T> Empty = new(ImmutableArray<T>.Empty);

    public ImmutableArray<T> Values => values;

    public bool IsEmpty => values.IsEmpty;
    public int Count => values.Length;

    public T this[int index] => values[index];

    public bool Equals(EquatableArray<T> other) => Values.SequenceEqual(other.Values);

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        var hash = 0;
        foreach (var item in values)
        {
            hash = unchecked((hash * 31) + item.GetHashCode());
        }

        return hash;
    }

    public ImmutableArray<T>.Enumerator GetEnumerator() => values.GetEnumerator();
}
