namespace CodeChops.Idioma;

/// <summary>
/// Declares the languages of your assembly, the default language first.
/// For example: <c>[assembly: SupportedLanguages("en", "nl")]</c>.
/// The build then makes sure every text in the assembly exists in each of them.
/// </summary>
/// <remarks>
/// <para>
/// Put the attribute once in any file of the assembly. You can then write a text in three ways, and each demands every
/// language:
/// </para>
/// <list type="bullet">
/// <item>A set: one class per language, for a library or a larger group of texts. See
/// <see cref="ILocalizationSet"/>.</item>
/// <item>An inline text: <c>LocalizedText.Inline(en: "Checkout", nl: "Afrekenen")</c>. The source generator
/// writes this method with one required argument per language, so leaving a language out doesn't compile.</item>
/// <item>An attribute on a type, a property or an enum member, for its label:
/// <c>[Localized(en: "City", nl: "Plaats")]</c>. The source generator writes the attribute with the same arguments
/// as <c>Inline</c>. <see cref="LocalizedText.GetTextByMember{T}(string)"/> gives the text of a member, and
/// <see cref="LocalizedText.GetTextOfType{T}()"/> that of a type.</item>
/// </list>
/// <para>
/// To declare the same languages in several projects, such as an app and its test project, set the MSBuild property
/// in place of the attribute: <c>&lt;SupportedLanguages&gt;en;nl&lt;/SupportedLanguages&gt;</c>. In a
/// <c>Directory.Build.props</c>, it serves every project below it. The package writes this attribute from it, the
/// default language first.
/// </para>
/// <para>
/// Every text is a <see cref="string"/>. It holds the wording for the user's language at the moment you read it. Read
/// a text where you show it, because a string kept in a static field stays in the language of the first user.
/// </para>
/// <para>
/// An application always declares its languages, even without texts of its own (<c>LOC101</c>), because they're the
/// languages its users get. Its first language is the fallback for every text, including the texts of the libraries
/// it uses. See <see cref="LocalizedText"/>. A library's languages only describe the library's own texts.
/// </para>
/// <para>
/// The build takes a project for an application when it builds an executable or an Android app. A project that a host
/// loads, such as an AWS Lambda function, builds as a library. It says it's the application with an MSBuild property in
/// its project file: <c>&lt;IdiomaApplication&gt;true&lt;/IdiomaApplication&gt;</c>.
/// </para>
/// <para>
/// To add a language, add it to the list. The build then reports every text without it, including those of the
/// libraries you use, so you can work through them. Each language is a culture name in any letter case, neutral
/// (<c>en</c>) or specific (<c>en-GB</c>). The build checks each one (<c>LOC102</c>).
/// </para>
/// <para>
/// To the build, a specific language is a language of its own, even when its neutral language is listed too. With
/// <c>en</c> and <c>en-GB</c> listed, every inline text takes <c>enGb:</c>. Every English set needs a British set next
/// to it (<c>LOC201</c>). That set can derive from the English set and add nothing. Leave <c>en-GB</c> out, and its
/// users see your English.
/// </para>
/// <para>
/// A library without this attribute has no texts of its own to translate. Neither <c>LocalizedText.Inline</c> nor
/// <c>[Localized]</c> exists there. It can still reword a library's set, or give a library's contract another
/// language.
/// </para>
/// <para>
/// The build reports each mistake with a code, such as <c>LOC201</c>.
/// <see href="https://github.com/Code-Chops/Idioma/blob/main/docs/build-errors.md">What the build rejects</see> lists
/// every code with its fix.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // In any file of the assembly, after its usings:
/// [assembly: SupportedLanguages("en", "nl")]
///
/// public static class ShopTexts
/// {
///     public static string Checkout => LocalizedText.Inline(en: "Checkout", nl: "Afrekenen");
/// }
/// </code>
/// </example>
// The generators find this type by its metadata name and read its arguments by position
// (Metadata_ShouldMatchWhatGeneratorsRead). The arguments aren't checked, because the build does (LOC102).
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class SupportedLanguagesAttribute : Attribute
{
    /// <summary>
    /// The default language, the first one listed, such as <c>en</c>.
    /// </summary>
    /// <remarks>
    /// In an application, every text falls back to it. See <see cref="LocalizedText"/>.
    /// </remarks>
    public string DefaultLanguage => this.Languages[0];

    /// <summary>
    /// Every language listed, the default language first, as the attribute writes it. The build checks each one
    /// (<c>LOC102</c>), so the attribute doesn't. To let the user choose one of your app's languages, read
    /// <see cref="LocalizationRegistry.SupportedLanguages"/> instead, which writes each in the letter case culture names
    /// use, such as <c>en-GB</c>.
    /// </summary>
    public ImmutableArray<string> Languages { get; }

    /// <summary>
    /// Declares the languages of this assembly, the default language first.
    /// </summary>
    /// <param name="defaultLanguage">
    /// The default language, such as <c>en</c>.
    /// </param>
    /// <param name="otherLanguages">
    /// The other languages, such as <c>nl</c>. Every text must exist in each of them too.
    /// </param>
    public SupportedLanguagesAttribute(string defaultLanguage, params string[] otherLanguages)
    {
        ArgumentException.ThrowIfNullOrEmpty(defaultLanguage);
        ArgumentNullException.ThrowIfNull(otherLanguages);

        this.Languages = [defaultLanguage, .. otherLanguages];
    }
}
