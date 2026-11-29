// ReSharper disable once CheckNamespace
namespace System;

// Lets list patterns compile on netstandard2.0, which lacks this type.
// ReSharper disable UnusedMember.Global
internal readonly struct Index : IEquatable<Index>
{
    public override string ToString()
    {
        var text = this.IsFromEnd ? "^" + this.Value : this.Value.ToString(Globalization.CultureInfo.InvariantCulture);
        return text;
    }

    // A position from the end is stored as its bitwise complement, as in the runtime.
    private readonly int _value;

    public Index(int value, bool fromEnd = false)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(nameof(value), "An index can't be negative.");

        this._value = fromEnd ? ~value : value;
    }

    public static Index Start => new(value: 0);

    public static Index End => new(value: 0, fromEnd: true);

    public int Value => this._value < 0 ? ~this._value : this._value;

    public bool IsFromEnd => this._value < 0;

    public static Index FromStart(int value)
    {
        return new Index(value);
    }

    public static Index FromEnd(int value)
    {
        return new Index(value, fromEnd: true);
    }

    public static implicit operator Index(int value) => FromStart(value);

    public int GetOffset(int length)
    {
        var offset = this.IsFromEnd ? length - this.Value : this.Value;
        return offset;
    }

    public bool Equals(Index other)
    {
        var equals = this._value == other._value;
        return equals;
    }

    public override bool Equals(object? obj)
    {
        var equals = obj is Index other && this.Equals(other);
        return equals;
    }

    public override int GetHashCode()
    {
        return this._value;
    }
}
