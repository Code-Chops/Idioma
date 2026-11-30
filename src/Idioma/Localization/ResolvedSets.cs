namespace CodeChops.Idioma;

/// <summary>
/// The set found so far for the texts of one contract, for a user of one culture. One set wins for every text of a
/// contract, with or without parameters, so it's kept once. Where it words the texts in a language they fall back to
/// alone, it's kept apart, because they need a scope of that language. A text whose set isn't kept finds its wording
/// anew on each call (<see cref="LocalizationRegistry.Word"/>).
/// </summary>
internal sealed class ResolvedSets<TContract>
    where TContract : class
{
    // What this thread read last, which nearly every text of a render asks for again. Per thread, because threads of a
    // server render for users of different languages at once.
    [ThreadStatic]
    private static ResolvedSets<TContract>? Last;

    // The culture object this thread asked Last for, which may be another object of the same name as the lookup's.
    [ThreadStatic]
    private static CultureInfo? LastAsked;

    public LocalizationRegistry.CultureLookup Lookup { get; }

    // Each set below is written as one reference, so a thread sees a set or none, and either is right.

    /// <summary>
    /// The set that words every text of the contract, which the generated class calls itself, because it needs no
    /// scope.
    /// </summary>
    public TContract? Set { get; private set; }

    /// <summary>
    /// For texts that fall back alone to a language that doesn't serve the user's culture, the set that words them
    /// there. That's for a culture the app shows whose contract lacks its set. A culture the app doesn't show needs no
    /// scope, so its set is <see cref="Set"/>.
    /// </summary>
    // Apart from Set, because the set's member must run in a scope of that language, so GeneratedCode calls it.
    public FallbackSet<TContract>? Fallback { get; private set; }

    public ResolvedSets(LocalizationRegistry.CultureLookup lookup)
    {
        this.Lookup = lookup;
    }

    /// <summary>
    /// The sets for a culture, in the registry of the whole app.
    /// </summary>
    public static ResolvedSets<TContract> Get(CultureInfo culture)
    {
        var registry = LocalizationRegistry.Current;
        var last = Last;

        // The registry is compared on every read, so a registration, which builds a new one, drops what a thread kept.
        if (last is not null && (ReferenceEquals(last.Lookup.Culture, culture) || ReferenceEquals(LastAsked, culture)) && ReferenceEquals(last.Lookup.Registry, registry))
            return last;

        last = registry.Resolve(culture).GetResolvedSets<TContract>();

        // Both written on this thread, one after the other, so the culture asked always belongs to the sets next to it.
        Last = last;
        LastAsked = culture;

        return last;
    }

    public void Keep(TContract set)
    {
        this.Set = set;
    }

    public void KeepFallback(TContract set, CultureInfo? culture)
    {
        this.Fallback = new FallbackSet<TContract>(set, culture);
    }
}
