namespace CodeChops.Idioma;

/// <summary>
/// The names to try when looking up a culture, most specific first:
/// <list type="number">
/// <item>The culture.</item>
/// <item>The same name without its script, where that's the same script: <c>zh-TW</c> after <c>zh-Hant-TW</c>.</item>
/// <item>Each parent culture.</item>
/// <item>The last of those names, with its subtags dropped one at a time.</item>
/// <item><c>no</c> after <c>nb</c> or <c>nn</c>, the two written forms of Norwegian.</item>
/// </list>
/// For <c>zh-Hant-TW</c> that's <c>zh-Hant-TW</c>, <c>zh-TW</c>, <c>zh-Hant</c>, then <c>zh</c>. A culture name
/// instead of a culture drops subtags by name alone. A Chinese name with a region gets its script on the way, so
/// <c>zh-TW</c> gives <c>zh-Hant</c> before <c>zh</c>, as its parent cultures do. The invariant culture gives no names.
/// </summary>
// Through CultureInfo.Parent, because a parent need not be a prefix of the name (zh-TW falls back to zh-Hant). By name
// as well, because under invariant globalization a culture has no parents, while en still serves en-GB. The registry
// keeps the names of each walk (LocalizationRegistry.Resolve and ResolveLanguage), so nothing is kept here.
internal readonly struct CultureFallback
{
    // Every script subtag has four letters (ISO 15924), and no other subtag has four letters in second place.
    private const int ScriptLength = 4;

    private CultureInfo? Culture { get; }
    private string? Name { get; }

    /// <summary>
    /// The default script of the languages that the build knows one for, such as <c>Hant</c> for <c>zh-TW</c>. They're
    /// the app's languages and those of the described sets (<see cref="LocalizationRegistry.AppScripts"/>).
    /// </summary>
    private FrozenDictionary<string, string>? Scripts { get; }

    public CultureFallback(CultureInfo culture, FrozenDictionary<string, string>? scripts = null)
    {
        Debug.Assert(culture is not null);

        this.Culture = culture;
        this.Scripts = scripts;
    }

    public CultureFallback(string name, FrozenDictionary<string, string>? scripts = null)
    {
        Debug.Assert(!String.IsNullOrWhiteSpace(name));

        this.Name = name;
        this.Scripts = scripts;
    }

    /// <summary>
    /// The names to try for a language code, as a user of that language gets them, so a text falling back to it shows
    /// what that user sees. By name alone where no culture has that name, such as where ICU calls <c>zh-yue</c>
    /// <c>yue</c>, because the walk of that culture would never try the code itself.
    /// </summary>
    public static CultureFallback OfLanguage(string language, FrozenDictionary<string, string>? scripts = null)
    {
        Debug.Assert(!String.IsNullOrWhiteSpace(language));

        var fallback = CultureName.GetCulture(language) is { } culture && String.Equals(culture.Name, language, StringComparison.OrdinalIgnoreCase)
            ? new CultureFallback(culture, scripts)
            : new CultureFallback(language, scripts);

        return fallback;
    }

    public Enumerator GetEnumerator()
    {
        return new Enumerator(this.Culture, this.Name, this.Scripts);
    }

    internal struct Enumerator(CultureInfo? culture, string? name, FrozenDictionary<string, string>? scripts)
    {
        public string Current { get; private set; } = "";
        private string? First { get; set; } = name;
        private CultureInfo? Next { get; set; } = culture;

        /// <summary>
        /// The first name without its script, to try right after it.
        /// </summary>
        private string? WithoutScript { get; set; }

        /// <summary>
        /// So the walk doesn't try it twice.
        /// </summary>
        private string? TriedWithoutScript { get; set; }

        /// <summary>
        /// The last name of the walk itself, which dropping a subtag starts from. Never the name without its script,
        /// because dropping a subtag from <c>zh-TW</c> would skip <c>zh-Hant</c>.
        /// </summary>
        private string Last { get; set; } = "";

        private bool HasStarted { get; set; }

        public bool MoveNext()
        {
            if (this.WithoutScript is { } withoutScript)
            {
                this.Current = this.TriedWithoutScript = withoutScript;
                this.WithoutScript = null;

                return true;
            }

            while (this.MoveToNextName())
            {
                if (this.TriedWithoutScript is { } tried && String.Equals(this.Last, tried, StringComparison.OrdinalIgnoreCase))
                    continue;

                this.Current = this.Last;

                if (!this.HasStarted)
                {
                    this.HasStarted = true;
                    this.WithoutScript = GetNameWithoutScript(this.Last, scripts);
                }

                return true;
            }

            return false;
        }

        private bool MoveToNextName()
        {
            if (this.First is { Length: > 0 } first)
            {
                this.Last = first;
                this.First = null;

                return true;
            }

            if (this.Next is { Name.Length: > 0 } next)
            {
                this.Last = next.Name;
                this.Next = next.Parent;

                return true;
            }

            this.Next = null;
            var separator = this.Last.LastIndexOf('-');

            if (separator < 0)
            {
                if (GetNorwegian(this.Last) is not { } norwegian)
                    return false;

                this.Last = norwegian;

                return true;
            }

            this.Last = GetChineseWithScript(this.Last) ?? this.Last[..separator];

            return true;
        }
    }

    /// <summary>
    /// <c>no</c> for <c>nb</c> and <c>nn</c>, the two written forms of Norwegian, or <see langword="null"/> for any other
    /// name. So a wording for <c>no</c> serves a user of <c>nb-NO</c>.
    /// </summary>
    // Windows' own culture data (NLS) gives nb and nn the parent no, and ICU, which .NET uses everywhere else, gives them
    // none. A Norwegian user's culture is nb-NO or nn-NO, so on ICU an app that declares no would serve nobody.
    private static string? GetNorwegian(string name)
    {
        var isWrittenForm = name.Equals("nb", StringComparison.OrdinalIgnoreCase) || name.Equals("nn", StringComparison.OrdinalIgnoreCase);
        return isWrittenForm ? "no" : null;
    }

    /// <summary>
    /// The parent of a Chinese culture of a region, which holds its script: <c>zh-Hant</c> for <c>zh-TW</c>,
    /// <c>zh-HK</c> and <c>zh-MO</c>, and <c>zh-Hans</c> for <c>zh-CN</c> and <c>zh-SG</c>. It's <see langword="null"/>
    /// for any other name.
    /// </summary>
    // The walk gets here only where the culture gave no parents, as under invariant globalization, or for a name alone.
    // Dropping the region would then go from zh-TW to zh and skip zh-Hant. These five are the cultures whose parent is no
    // prefix of their name.
    private static string? GetChineseWithScript(string name)
    {
        if (name.Length is not 5 || !name.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
            return null;

        var region = name.AsSpan(start: 3);

        if (region.Equals("TW", StringComparison.OrdinalIgnoreCase) || region.Equals("HK", StringComparison.OrdinalIgnoreCase) || region.Equals("MO", StringComparison.OrdinalIgnoreCase))
            return "zh-Hant";

        if (region.Equals("CN", StringComparison.OrdinalIgnoreCase) || region.Equals("SG", StringComparison.OrdinalIgnoreCase))
            return "zh-Hans";

        return null;
    }

    /// <summary>
    /// A culture name without its script, such as <c>zh-TW</c> for <c>zh-Hant-TW</c>. It's <see langword="null"/> where
    /// the script is missing or last. It's also <see langword="null"/> where the build gave the name without the script
    /// another default script. The build gives <c>sr-RS</c> <c>Cyrl</c>, so <c>sr-Latn-RS</c> doesn't try it. A name
    /// the build gave no script is tried.
    /// </summary>
    // A user's culture can carry its script, as zh-Hant-TW does on Apple platforms, where an app declares zh-TW. Its
    // parents are zh-Hant and zh, so the walk would never meet zh-TW.
    private static string? GetNameWithoutScript(string name, FrozenDictionary<string, string>? scripts)
    {
        // Told from the name first, because nearly every name has no script. A script is a second subtag of four letters,
        // such as Hant in zh-Hant-TW, with a subtag after it.
        var first = name.IndexOf('-', StringComparison.Ordinal);

        if (first < 2)
            return null;

        var scriptStart = first + 1;
        var end = name.IndexOf('-', scriptStart);

        if (end - scriptStart != ScriptLength)
            return null;

        for (var i = scriptStart; i < end; i++)
            if (!Char.IsAsciiLetter(name[i]))
                return null;

        var withoutScript = String.Concat(name.AsSpan(start: 0, first), name.AsSpan(end));

        var isOtherScript = scripts is not null
                            && scripts.TryGetValue(withoutScript, out var script)
                            && !script.AsSpan().Equals(name.AsSpan(scriptStart, ScriptLength), StringComparison.OrdinalIgnoreCase);

        return isOtherScript ? null : withoutScript;
    }
}
