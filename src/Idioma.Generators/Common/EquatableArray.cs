namespace CodeChops.Idioma.Generators;

/// <summary>
/// An immutable array that compares element by element. Use it for any sequence in a generator pipeline, because a step
/// is reused from cache only when its input compares equal.
/// </summary>
internal readonly struct EquatableArray<T>(ImmutableArray<T> array) : IEquatable<EquatableArray<T>>, IReadOnlyList<T>
    where T : IEquatable<T>
{
    public int Count => this.AsImmutableArray().Length;
    public int Length => this.AsImmutableArray().Length;
    public T this[int index] => this.AsImmutableArray()[index];

    /// <summary>
    /// The wrapped array, with a <see langword="default"/> value normalized to empty.
    /// </summary>
    public ImmutableArray<T> AsImmutableArray()
    {
        var normalized = array.IsDefault ? ImmutableArray<T>.Empty : array;
        return normalized;
    }

    public bool Equals(EquatableArray<T> other)
    {
        var equals = this.AsImmutableArray().SequenceEqual(other.AsImmutableArray());
        return equals;
    }

    public override bool Equals(object? obj)
    {
        var equals = obj is EquatableArray<T> other && this.Equals(other);
        return equals;
    }

    public override int GetHashCode()
    {
        var hash = 17;
        foreach (var item in this.AsImmutableArray())
            hash = (hash * 31) + (item?.GetHashCode() ?? 0);

        return hash;
    }

    /// <summary>
    /// Whether an item matches, without the boxing of LINQ's <c>Any</c>.
    /// </summary>
    public bool Any(Func<T, bool> predicate)
    {
        foreach (var item in this.AsImmutableArray())
            if (predicate(item))
                return true;

        return false;
    }

    public ImmutableArray<T>.Enumerator GetEnumerator()
    {
        return this.AsImmutableArray().GetEnumerator();
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return ((IEnumerable<T>)this.AsImmutableArray()).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)this.AsImmutableArray()).GetEnumerator();
    }
}
