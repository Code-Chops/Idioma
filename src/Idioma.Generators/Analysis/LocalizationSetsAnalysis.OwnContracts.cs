namespace CodeChops.Idioma.Generators;

/// <inheritdoc cref="LocalizationSetsAnalysis"/>
internal sealed partial record LocalizationSetsAnalysis
{
    /// <summary>
    /// Checks that each contract written by hand has a set for every language (<c>LOC201</c>), reported at the
    /// attribute. An excluded set counts for its language, but doesn't make its contract seen on its own.
    /// </summary>
    private static void AnalyzeOwnContracts(
        ImmutableArray<DiscoveredLocalization> sets,
        ImmutableArray<DiscoveredLocalization> excluded,
        DeclaredLanguages declared,
        string defaultLanguage,
        ImmutableArray<LocalizationSetsFinding>.Builder findings)
    {
        var contracts = sets
            .SelectMany(static set => set.OwnContracts)
            .Distinct()
            .OrderBy(static contract => contract.FullName, StringComparer.Ordinal);

        foreach (var ownContract in contracts)
        {
            var members = sets.Where(set => set.OwnContracts.AsImmutableArray().Contains(ownContract)).ToArray();

            var excludedMembers = excluded.Where(set => set.OwnContracts.AsImmutableArray().Contains(ownContract)).ToArray();

            // A contract nested in a class, or with type arguments, has dots of its own.
            var contract = ownContract.FullName;
            var contractNamespace = ownContract.Namespace;
            var baseName = GetContractBaseName(ownContract.SimpleName);

            // A set reported for its missing contract (LOC205) already says what to do about its language.
            var misdeclared = sets.Where(other => other.Language is not null
                && String.Equals(other.Namespace, contractNamespace, StringComparison.Ordinal)
                && IsMissingContract(other, defaultLanguage)
                && String.Equals(LocalizationDiscovery.DeriveBaseName(other.Name, other.Language), baseName, StringComparison.Ordinal)).ToArray();

            foreach (var code in declared.Codes)
            {
                if (members.Any(set => IsSetOf(set, code))
                    || excludedMembers.Any(set => IsSetOf(set, code))
                    || misdeclared.Any(set => IsSetOf(set, code)))
                {
                    continue;
                }

                // Public when one of the contract's sets is.
                var setName = $"{baseName}{SupportedLanguages.ToTypeSuffix(code)}";
                var (suggestion, newSet) = SuggestSet(setName, SupportedLanguages.SetInterface, ownContract.Name, code, contractNamespace, members.Any(static set => set.IsPublic), members);

                findings.Add(new LocalizationSetsFinding(
                    LocalizationSetsRule.MissingLanguage,
                    declared.AttributeLocation,
                    new EquatableArray<string>([contract, code, suggestion, declared.Name]),
                    SuggestedName: setName,
                    NewSet: newSet));
            }
        }
    }
}
