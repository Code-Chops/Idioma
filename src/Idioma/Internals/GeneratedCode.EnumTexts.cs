using System.Reflection;

namespace CodeChops.Idioma.Internals;

/// <inheritdoc cref="GeneratedCode"/>
public static partial class GeneratedCode
{
    /// <summary>
    /// <para>
    /// <b>Don't use this method directly! This code is called by source-generated code.</b>
    /// </para>
    /// <para>
    /// The text a set gives a value of an enum, where one registered its texts
    /// (<see cref="RegisterEnumTexts{TEnum, TContract}"/>), or <see langword="null"/>. <c>GetText()</c> of an enum whose
    /// members are marked <c>[Localized]</c> asks this first.
    /// </para>
    /// </summary>
    /// <typeparam name="TEnum">The enum.</typeparam>
    /// <param name="value">The value to give the text of.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static string? GetEnumText<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        // Null for nearly every enum, where no set registered its texts.
        if (EnumTexts<TEnum>.Chosen is not { } chosen)
            return null;

        // A registration since, or the app registering its languages, may change which one wins.
        if (!chosen.IsCurrent)
            chosen = EnumTexts<TEnum>.Choose();

        var text = chosen.GetText?.Invoke(value);
        return text;
    }

    /// <summary>
    /// <para>
    /// <b>Don't use this method directly! This code is called by source-generated code.</b>
    /// </para>
    /// <para>
    /// Gives the values of an enum the texts of a set of it. Every set of an enum registers this when the assembly
    /// that holds the set starts.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <para>
    /// The texts replace those the enum's members are marked <c>[Localized]</c> with in the enum's own assembly. That
    /// assembly's <c>GetText()</c> then gives the set's wording, in the languages of the set.
    /// </para>
    /// <para>
    /// <c>LocalizedText.GetTextByValue</c> gives them too, also for an enum without <c>[Localized]</c> members, such as
    /// <see cref="DayOfWeek"/>.
    /// </para>
    /// <para>
    /// Where the app registers texts of an enum, its texts give them, also when a library registers texts of that enum
    /// later, such as one the app loads lazily. The app is the assembly that registered the languages
    /// (<see cref="RegisterLanguages"/>).
    /// </para>
    /// <para>
    /// Without texts of the app, those of the enum's own assembly give them, so <c>LocalizedText.GetTextByValue</c>
    /// gives the text of that assembly's <c>GetText()</c>. Between two other libraries, the texts registered last give
    /// them.
    /// </para>
    /// </remarks>
    /// <typeparam name="TEnum">The enum.</typeparam>
    /// <typeparam name="TContract">The contract of the set, which tells the assembly that holds it.</typeparam>
    /// <param name="getText">
    /// Gives a value of the enum the set's text, or <see langword="null"/> for a value the set has no text of. Such a
    /// value keeps the text its member is marked <c>[Localized]</c> with, such as a member a newer version of the
    /// enum's assembly adds.
    /// </param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterEnumTexts<TEnum, TContract>(Func<TEnum, string?> getText)
        where TEnum : struct, Enum
        where TContract : class
    {
        Debug.Assert(getText is not null);

        EnumTexts<TEnum>.Add(typeof(TContract).Assembly, getText);

        // So a value whose enum only shows at run time reaches the texts too. The generic method writes the cast, so
        // nothing needs code generated at run time.
        EnumValueTexts.RegisterSets(typeof(TEnum), static value => GetTextOfSets((TEnum)value));
    }

    /// <summary>
    /// <para>
    /// <b>Don't use this method directly! This code is called by source-generated code.</b>
    /// </para>
    /// <para>
    /// Registers the <c>GetText()</c> that the enum's own assembly writes for its members marked <c>[Localized]</c>, so
    /// <c>LocalizedText.GetTextByValue</c> gives the text it gives. The assembly's generated registrar calls this once.
    /// </para>
    /// </summary>
    /// <typeparam name="TEnum">The enum.</typeparam>
    /// <param name="getText">The generated <c>GetText()</c>, which asks the sets that registered texts of the enum first.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterGetText<TEnum>(Func<TEnum, string> getText)
        where TEnum : struct, Enum
    {
        Debug.Assert(getText is not null);

        EnumValueTexts.RegisterOwn(typeof(TEnum), value => getText((TEnum)value));
    }

    /// <summary>
    /// <para>
    /// <b>Don't use this method directly! This code is called by source-generated code.</b>
    /// </para>
    /// <para>
    /// The text of a value that isn't a member of a <see cref="FlagsAttribute"/> enum, such as a combination of flags.
    /// Each flag gives its own text, separated as <c>ToString()</c> separates them: <c>Lezen, Schrijven</c>. The
    /// generated <c>GetText()</c> of such an enum calls this for a value it has no text of.
    /// </para>
    /// </summary>
    /// <remarks>
    /// A value that no flags make, such as a number no member has, shows as <c>ToString()</c> writes it.
    /// </remarks>
    /// <typeparam name="TEnum">The enum.</typeparam>
    /// <param name="value">The value to give the text of.</param>
    /// <param name="getTextOfFlag">Gives a single flag its text, as the generated <c>GetText()</c> does.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static string GetTextOfFlags<TEnum>(TEnum value, Func<TEnum, string> getTextOfFlag)
        where TEnum : struct, Enum
    {
        Debug.Assert(getTextOfFlag is not null);

        // Only a combination of flags makes ToString() write a separator, because a member's name can't hold one. So
        // a flag passed back here returns at once.
        var written = value.ToString();

        if (!written.Contains(FlagSeparator, StringComparison.Ordinal))
            return written;

        var flags = written.Split(FlagSeparator);

        for (var i = 0; i < flags.Length; i++)
            if (Enum.TryParse<TEnum>(flags[i], out var flag))
                flags[i] = getTextOfFlag(flag);

        var text = String.Join(FlagSeparator, flags);
        return text;
    }

    /// <summary>
    /// What <see cref="Enum.ToString()"/> writes between the flags of a combination.
    /// </summary>
    private const string FlagSeparator = ", ";

    /// <summary>
    /// The text the sets that registered texts of an enum give a value, for an enum whose own assembly wrote no
    /// <c>GetText()</c>, such as one without <c>[Localized]</c> members. A value without a text shows as
    /// <c>ToString()</c> writes it, and a combination of flags gives the text of each flag.
    /// </summary>
    private static string GetTextOfSets<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        var text = GetEnumText(value) ?? GetTextOfFlags(value, static flag => GetEnumText(flag) ?? flag.ToString());
        return text;
    }

    /// <summary>
    /// Per enum, every registration of <see cref="RegisterEnumTexts{TEnum, TContract}"/> and the one that wins.
    /// </summary>
    private static class EnumTexts<TEnum>
        where TEnum : struct, Enum
    {
        /// <summary>
        /// A static field per enum, so <c>GetText()</c> reads it on every call without a lookup.
        /// </summary>
        public static ChosenTexts? Chosen { get; private set; }

        /// <summary>
        /// In the order they came.
        /// </summary>
        private static ImmutableArray<Registration> Registered = [];

        public static void Add(Assembly assembly, Func<TEnum, string?> getText)
        {
            ImmutableInterlocked.Update(
                location: ref Registered,
                transformer: static (registered, added) => registered.Add(added),
                transformerArgument: new Registration(assembly, getText));

            Choose();
        }

        /// <summary>
        /// The app's last registration, or else the last of the enum's own assembly, or else the last one. The app's
        /// wins also over a library that loaded later.
        /// </summary>
        // The enum's own assembly comes before other libraries, because its set gives that assembly's public GetText().
        // So LocalizedText.GetTextByValue gives the text that GetText() gives, whichever library loaded last.
        public static ChosenTexts Choose()
        {
            // Read once, so the choice holds what it was made from. A registration meanwhile makes the next read choose
            // again (ChosenTexts.IsCurrent).
            var registered = Registered;
            var application = LocalizationRegistry.ApplicationAssembly;
            var enumAssembly = typeof(TEnum).Assembly;

            Registration? last = null;
            Registration? lastOfApplication = null;
            Registration? lastOfEnumAssembly = null;

            foreach (var registration in registered)
            {
                last = registration;

                if (ReferenceEquals(registration.Assembly, application))
                    lastOfApplication = registration;

                if (ReferenceEquals(registration.Assembly, enumAssembly))
                    lastOfEnumAssembly = registration;
            }

            var chosen = new ChosenTexts(registered, application, (lastOfApplication ?? lastOfEnumAssembly ?? last)?.GetText);
            Chosen = chosen;

            return chosen;
        }

        public sealed class Registration(Assembly assembly, Func<TEnum, string?> getText)
        {
            public Assembly Assembly { get; } = assembly;
            public Func<TEnum, string?> GetText { get; } = getText;
        }

        /// <summary>
        /// The registration that wins, with the registrations and the app it was chosen from.
        /// </summary>
        public sealed class ChosenTexts(
            ImmutableArray<Registration> registered,
            Assembly? application,
            Func<TEnum, string?>? getText)
        {
            public Func<TEnum, string?>? GetText { get; } = getText;

            /// <summary>
            /// Compared by reference, because the registrations are replaced as a whole.
            /// </summary>
            public bool IsCurrent => this.From == Registered && ReferenceEquals(this.Application, LocalizationRegistry.ApplicationAssembly);

            private ImmutableArray<Registration> From { get; } = registered;
            private Assembly? Application { get; } = application;
        }
    }
}
