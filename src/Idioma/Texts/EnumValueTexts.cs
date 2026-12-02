namespace CodeChops.Idioma;

/// <summary>
/// Per enum, the function that gives a value the text <c>GetText()</c> gives, for a value whose enum your code only has
/// at run time. <see cref="LocalizedText.GetTextByValue"/> reads from it.
/// </summary>
/// <remarks>
/// <para>
/// An enum gets its function from one of two places:
/// </para>
/// <list type="bullet">
/// <item>The <c>GetText()</c> its own assembly writes for its members marked <c>[Localized]</c>
/// (<see cref="Internals.GeneratedCode.RegisterGetText{TEnum}"/>). That one asks the sets of the enum first.</item>
/// <item>The sets that registered texts of the enum
/// (<see cref="Internals.GeneratedCode.RegisterEnumTexts{TEnum, TContract}"/>), for an enum without such a
/// <c>GetText()</c>.</item>
/// </list>
/// </remarks>
internal static class EnumValueTexts
{
    /// <summary>
    /// Replaced as a whole when an enum gets its function. That's rare, because each assembly registers once.
    /// </summary>
    private static ImmutableDictionary<Type, Source> SourcesByEnum = ImmutableDictionary<Type, Source>.Empty;

    /// <summary>
    /// The enums whose assembly's module initializer a lookup ran, so it runs once per enum.
    /// </summary>
    private static ImmutableHashSet<Type> Initialized = ImmutableHashSet<Type>.Empty;

    /// <summary>
    /// The text <c>GetText()</c> gives the value, or <see langword="null"/> where neither its enum's assembly nor a set
    /// registered a function for its enum.
    /// </summary>
    public static string? Get(Enum value)
    {
        Debug.Assert(value is not null);

        var type = value.GetType();

        // The enum's assembly registers its GetText() when its code first runs. A plugin's enum may come without that,
        // so the first lookup runs it. The function of a set doesn't tell, because a set of another assembly may
        // register first.
        if (!SourcesByEnum.TryGetValue(type, out var source) || !source.IsOwn)
            source = RegisterAssemblyOf(type) ?? source;

        var text = source?.GetText(value);
        return text;
    }

    /// <summary>
    /// Adds the <c>GetText()</c> of an enum's own assembly. It replaces the function of the sets, because it asks the
    /// sets first.
    /// </summary>
    public static void RegisterOwn(Type enumType, Func<Enum, string> getText)
    {
        Debug.Assert(enumType is not null);
        Debug.Assert(getText is not null);

        var source = new Source(getText, IsOwn: true);

        ImmutableInterlocked.AddOrUpdate(ref SourcesByEnum, enumType, source, (_, _) => source);
    }

    /// <summary>
    /// Adds the function that gives the values of an enum the texts of the set that wins for it. It never replaces
    /// another function, because that one either asks the sets first or already asks which set wins.
    /// </summary>
    public static void RegisterSets(Type enumType, Func<Enum, string> getText)
    {
        Debug.Assert(enumType is not null);
        Debug.Assert(getText is not null);

        ImmutableInterlocked.TryAdd(ref SourcesByEnum, enumType, new Source(getText, IsOwn: false));
    }

    /// <summary>
    /// Runs the module initializer of the enum's assembly once, and gives the function registered for the enum since,
    /// or <see langword="null"/> where it ran before.
    /// </summary>
    private static Source? RegisterAssemblyOf(Type type)
    {
        if (Initialized.Contains(type))
            return null;

        ModuleInitializers.Run(type);
        ImmutableInterlocked.Update(ref Initialized, static (initialized, type) => initialized.Add(type), type);

        var source = SourcesByEnum.GetValueOrDefault(type);
        return source;
    }

    /// <summary>
    /// A function that gives a value of an enum its text, and whether the enum's own assembly registered it.
    /// </summary>
    private sealed record Source(Func<Enum, string> GetText, bool IsOwn);
}
