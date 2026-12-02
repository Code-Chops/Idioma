namespace CodeChops.Idioma.Generators;

/// <summary>
/// Tells an enum of flags, whose combinations the generated <c>GetText()</c> gives the text of each flag.
/// </summary>
internal static class EnumFlags
{
    /// <summary>
    /// Whether the enum is marked <see cref="FlagsAttribute"/>, so <c>ToString()</c> writes a combination of flags as
    /// their names, such as <c>Read, Write</c>.
    /// </summary>
    public static bool IsFlags(INamedTypeSymbol @enum)
    {
        var isFlags = @enum.GetAttributes().Any(static attribute => attribute.AttributeClass is
        {
            Name: nameof(FlagsAttribute),
            ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true },
        });

        return isFlags;
    }
}
