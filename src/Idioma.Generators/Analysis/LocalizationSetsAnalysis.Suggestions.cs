namespace CodeChops.Idioma.Generators;

/// <inheritdoc cref="LocalizationSetsAnalysis"/>
internal sealed partial record LocalizationSetsAnalysis
{
    /// <summary>
    /// A name that ends in the suffix: <c>ShopLocalizationen</c> becomes <c>ShopLocalizationEn</c>, and
    /// <c>ShopTexts</c> becomes <c>ShopTextsEn</c>.
    /// </summary>
    private static string SuggestNameEndingIn(string name, string suffix)
    {
        var suggestedName = name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(startIndex: 0, name.Length - suffix.Length) + suffix
            : name + suffix;

        return suggestedName;
    }

    /// <summary>
    /// Whether a set's name is the suffix alone, as a class named <c>En</c> is.
    /// </summary>
    private static bool IsSuffixAlone(string name, string suffix)
    {
        var isSuffixAlone = String.Equals(name, suffix, StringComparison.OrdinalIgnoreCase);
        return isSuffixAlone;
    }

    /// <summary>
    /// Reports a default-language set named only its language suffix (<c>LOC200</c>). No name is suggested, because
    /// only its author knows what the set holds.
    /// </summary>
    private static LocalizationSetsFinding SuffixAlone(DiscoveredLocalization set, string suffix)
    {
        var finding = new LocalizationSetsFinding(
            LocalizationSetsRule.CannotExtend,
            set.Location,
            new EquatableArray<string>([set.Name, $"its name is {suffix} alone, the suffix of the default language, so no name is left for the generated class", $"Put a name before the suffix, as in ShopLocalization{suffix}."]));

        return finding;
    }

    /// <summary>
    /// The set to add for a missing language, as the diagnostic names it and as the code fix writes it. A region of a
    /// language that has a set derives from that set: <c>'class ShopLocalizationEnGb : ShopLocalizationEn'</c>.
    /// </summary>
    /// <param name="setInterface">What the set lists before its contract (<see cref="GetLocalizationSetInterface"/>).</param>
    /// <param name="contract">The contract as the namespace of the new set names it.</param>
    /// <param name="isPublic">Whether a set that implements the contract is public.</param>
    /// <param name="sets">The sets of the contract, to find one of the region's language.</param>
    private static (string Suggestion, NewLocalizationSet NewSet) SuggestSet(
        string setName,
        string setInterface,
        string contract,
        string code,
        string @namespace,
        bool isPublic,
        IEnumerable<DiscoveredLocalization> sets)
    {
        // The nearest unsealed one: zh-Hans before zh for zh-Hans-CN.
        var above = sets
            .Where(set => set is { Language: not null, IsSealed: false } && !IsSetOf(set, code) && SupportedLanguages.Serves(set.Language, code))
            .OrderByDescending(static set => set.Language!.Length)
            .ThenBy(static set => set.MetadataName, StringComparer.Ordinal)
            .FirstOrDefault();

        if (above.Language is null)
        {
            var declaration = $"{(isPublic ? "public" : "internal")} class {setName} : {setInterface}, {contract}";
            return (SupportedLanguages.SuggestSet(setName, contract, setInterface), new NewLocalizationSet(@namespace, declaration));
        }

        // As accessible as its base, which a derived class can't exceed.
        var keyword = above.IsRecord ? "record" : "class";
        var baseClass = String.Equals(above.Namespace, @namespace, StringComparison.Ordinal)
            ? CodeEscaping.EscapeIdentifier(above.Name)
            : above.FullyQualifiedName;

        var suggestion = $"'{keyword} {setName} : {above.Name}', which keeps the wording of '{above.Language}' for every text it doesn't override";
        var derived = $"{(above.IsPublic ? "public" : "internal")} {keyword} {setName} : {baseClass}";

        return (suggestion, new NewLocalizationSet(@namespace, derived));
    }

    /// <summary>
    /// What a set lists before its contract: <c>ILocalizationSet</c>, or <c>IEnumLocalizationSet&lt;OrderStatus&gt;</c>
    /// for an enum's texts.
    /// </summary>
    private static string GetLocalizationSetInterface(DiscoveredLocalization defaultSet)
    {
        if (defaultSet.OfContract.Enums.Length is 0)
            return SupportedLanguages.SetInterface;

        var setInterface = String.Join(", ", defaultSet.OfContract.Enums.Select(@enum =>
        {
            var name = String.Equals(@enum.Namespace, defaultSet.Namespace, StringComparison.Ordinal)
                ? @enum.Name
                : @enum.FullyQualifiedName;

            return $"{SupportedLanguages.EnumSetInterface}<{name}>";
        }));

        return setInterface;
    }

    /// <summary>
    /// <c>GridLocalizationDe</c> for <c>Lib.IGridLocalization</c>.
    /// </summary>
    private static string SuggestSetName(string contract, string code)
    {
        var setName = $"{GetContractBaseName(contract)}{SupportedLanguages.ToTypeSuffix(code)}";
        return setName;
    }

    /// <summary>
    /// The name a contract's sets share before their suffix: <c>GridLocalization</c> for <c>Lib.IGridLocalization</c>.
    /// </summary>
    internal static string GetContractBaseName(string contract)
    {
        var name = LocalizationDiscovery.GetSimpleName(contract);

        var baseName = name.Length > 1 && name[0] == 'I' && Char.IsUpper(name[1]) ? name.Substring(1) : name;
        return baseName;
    }
}
