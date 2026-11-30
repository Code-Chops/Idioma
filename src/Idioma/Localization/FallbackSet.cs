namespace CodeChops.Idioma;

/// <summary>
/// A set that words the texts of a contract on every call in a language they fall back to, with that language's
/// culture. One object, so a thread reads the set and its culture together.
/// </summary>
internal sealed class FallbackSet<TContract>(TContract set, CultureInfo? culture)
    where TContract : class
{
    public TContract Set { get; } = set;

    /// <summary>
    /// <see langword="null"/> where this machine has no culture for the language, and then no scope is entered.
    /// </summary>
    public CultureInfo? Culture { get; } = culture;

    /// <summary>
    /// The wording of a text without parameters, in a scope of the language, so a text the wording shows follows it.
    /// </summary>
    /// <exception cref="InvalidOperationException">When the set gives <see langword="null"/> as the wording.</exception>
    public string Word(string name, Func<TContract, string?> select)
    {
        using var scope = new WordingScope(this.Culture);

        var wording = select(this.Set) ?? throw LocalizationRegistry.CreateNullWordingException(this.Set, name);
        return wording;
    }

    /// <summary>
    /// The wording of a text with parameters, in a scope of the language, so a text the wording shows follows it. The
    /// values keep the user's format, because the scope changes only the UI culture.
    /// </summary>
    /// <exception cref="InvalidOperationException">When the set gives <see langword="null"/> as the wording.</exception>
    public string Word<TValues>(string name, Func<TContract, TValues, string?> select, TValues values)
    {
        using var scope = new WordingScope(this.Culture);

        var wording = select(this.Set, values) ?? throw LocalizationRegistry.CreateNullWordingException(this.Set, name);
        return wording;
    }
}
