namespace CodeChops.Idioma;

/// <summary>
/// The texts that sets registered for the values of enums (<see cref="Internals.GeneratedCode.RegisterEnumTexts{TEnum, TContract}"/>),
/// by the enum, for a value whose enum your code only has at run time. <see cref="LocalizedText.GetTextByValue"/> reads
/// from it.
/// </summary>
internal static class EnumValueTexts
{
    /// <summary>
    /// Replaced as a whole when an enum gets its first registration. That's rare, because a set registers once.
    /// </summary>
    private static ImmutableDictionary<Type, Func<Enum, string?>> TextsByEnum = ImmutableDictionary<Type, Func<Enum, string?>>.Empty;

    /// <summary>
    /// The text a set gives the value, or <see langword="null"/> where no set registered texts for its enum or the set
    /// has no text of the value.
    /// </summary>
    public static string? Get(Enum value)
    {
        Debug.Assert(value is not null);

        var text = TextsByEnum.TryGetValue(value.GetType(), out var getText)
            ? getText(value)
            : null;

        return text;
    }

    /// <summary>
    /// Adds the function that gives the values of an enum the texts of the set that wins for it. A later registration
    /// of the same enum keeps the first function, because that one already asks which set wins.
    /// </summary>
    public static void Register(Type enumType, Func<Enum, string?> getText)
    {
        Debug.Assert(enumType is not null);
        Debug.Assert(getText is not null);

        ImmutableInterlocked.TryAdd(ref TextsByEnum, enumType, getText);
    }
}
