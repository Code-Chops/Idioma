using System.Composition;
using System.Text;
using CodeChops.Idioma.Generators;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Text;

namespace CodeChops.Idioma.CodeFixes;

/// <summary>
/// Fixes a text of a set whose wording holds a format-string placeholder (<c>LOC403</c>) by writing a parameter in
/// place of each placeholder. A property becomes a method in every language of this assembly at once. A method uses
/// its own parameters, the first for <c>{0}</c>.
/// </summary>
/// <remarks>
/// <para>
/// A property takes the parameters of the contract's method of that name, if there is one. Otherwise it takes one
/// <c>object?</c> parameter per placeholder number (<c>arg0</c> for <c>{0}</c>), counted over every language, so each
/// language gets the same parameters.
/// </para>
/// <para>
/// The same text of every other set of this assembly becomes a method too, so each set still implements the contract.
/// So does that of another class or struct that implements the contract, such as a test double. A set without a
/// placeholder then leaves the value out, which the build reports (<c>LOC402</c>). A read of <c>base.Greeting</c>
/// becomes <c>base.Greeting(arg0)</c>. An attribute a method can't take, such as <c>[StringSyntax]</c>, is left out.
/// </para>
/// <para>The fix changes every language or none. There's no fix for:</para>
/// <list type="bullet">
/// <item>a standalone text, which has no parameter to take the value.</item>
/// <item>a wording in a raw string, unless another language's fix makes its property a method.</item>
/// <item>a wording whose closing quote is missing.</item>
/// <item>a text that can't be a method, such as one with a setter, one the constructor assigns, or a partial property.</item>
/// <item>a text other code uses as a property of a set, because that code would stop compiling.</item>
/// <item>a text code names on the generated class, in <see langword="nameof"/> or as an attribute's resource, because that would fail at run time.</item>
/// <item>a text code shows where the name of a method compiles without an error or a warning, such as in an
/// interpolated string, because users would see the name of a type.</item>
/// <item>a text of an enum member, which the contract takes from the enum.</item>
/// <item>a text of a contract the build doesn't generate here, because the fix doesn't change a contract.</item>
/// <item>a property that overrides one of another assembly.</item>
/// <item>a placeholder without a parameter.</item>
/// <item>a parameter name the text already uses or declares, such as a local.</item>
/// </list>
/// <para>
/// Other code counts in this project and in each project of the solution that depends on it. Those other projects are
/// read once the fix is chosen. So the light bulb still offers the fix for a text that their code uses, and the fix
/// then changes nothing.
/// </para>
/// <para>
/// A string passed to a method, such as <c>string.Format</c>, stays as it is, because the method may fill it in.
/// </para>
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PlaceholderCodeFixProvider))]
[Shared]
public sealed partial class PlaceholderCodeFixProvider : CodeFixProvider
{
    private const string EquivalenceKey = "FillInPlaceholders";

    /// <summary>
    /// Changes each text once, though each of its wordings has a diagnostic. The project is read once for all of them
    /// (<see cref="ProjectTexts"/>).
    /// </summary>
    private static readonly FixAllProvider FixAll = new ReplaceNodesFixAllProvider<MemberDeclarationSyntax>(
        "Replace the placeholders with parameters",
        EquivalenceKey,
        static (root, semanticModel, diagnostic, cancellationToken) => FindText(root, diagnostic) is { } text ? Fix(text, semanticModel, cancellationToken)?.Replacements : null,
        prepare: static (root, semanticModel, diagnostic) =>
        {
            // So one pass finds the uses of every property that may become a method.
            if (FindText(root, diagnostic) is PropertyDeclarationSyntax property)
                ProjectTexts.Of(semanticModel.Compilation).ExpectUsesOf(property.Identifier.ValueText);
        },
        findStart: FindText,
        isApplicableAsync: static async (project, root, semanticModel, diagnostic, cancellationToken) =>
            FindText(root, diagnostic) is not { } text
            || Fix(text, semanticModel, cancellationToken) is not { } fix
            || !await IsUsedInDependentProjectsAsync(project, ProjectTexts.Of(semanticModel.Compilation), fix, cancellationToken).ConfigureAwait(false));

    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [PlaceholderAnalyzer.PlaceholderDiagnosticId];

    public override FixAllProvider GetFixAllProvider()
    {
        return FixAll;
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var document = context.Document;
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
            return;

        foreach (var diagnostic in context.Diagnostics)
        {
            // Whether there's a fix depends on the other languages and the text's uses. It's cached (ProjectTexts).
            if (FindText(root, diagnostic) is not { } text || Fix(text, semanticModel, context.CancellationToken) is not { } fix)
                continue;

            var title = text is PropertyDeclarationSyntax property
                ? $"Make '{property.Identifier.ValueText}' a method"
                : "Replace the placeholders with the parameters";

            var projectTexts = ProjectTexts.Of(semanticModel.Compilation);

            context.RegisterCodeFix(
                CodeAction.Create(
                    title,
                    createChangedSolution: cancellationToken => ApplyAsync(document.Project, projectTexts, fix, cancellationToken),
                    equivalenceKey: EquivalenceKey),
                diagnostic);
        }
    }

    /// <summary>
    /// The solution with a text fixed, or as it is when code of a project that depends on this one still uses the
    /// text as a property (<see cref="IsUsedInDependentProjectsAsync"/>).
    /// </summary>
    // The other projects are read once the fix is chosen, because that compiles each of them, and a light bulb asks for
    // its fixes each time the caret lands on the line.
    private static async Task<Solution> ApplyAsync(
        Project project,
        ProjectTexts projectTexts,
        TextFix fix,
        CancellationToken cancellationToken)
    {
        var solution = project.Solution;

        if (await IsUsedInDependentProjectsAsync(project, projectTexts, fix, cancellationToken).ConfigureAwait(false))
            return solution;

        var result = await CodeFixSupport.ReplaceNodesAsync(solution, fix.Replacements.Keys, changed => fix.Replacements[changed], cancellationToken).ConfigureAwait(false);
        return result;
    }

    /// <summary>
    /// The property or method of a set a diagnostic sits in, or <see langword="null"/> for a standalone text, whose
    /// diagnostic sits on an argument.
    /// </summary>
    private static MemberDeclarationSyntax? FindText(SyntaxNode root, Diagnostic diagnostic)
    {
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case ArgumentSyntax or AttributeArgumentSyntax:
                    return null;
                case PropertyDeclarationSyntax or MethodDeclarationSyntax:
                    return (MemberDeclarationSyntax)ancestor;
                case MemberDeclarationSyntax:
                    return null;
            }
        }

        return null;
    }

    /// <summary>
    /// The text with a parameter in place of each placeholder, and for a property also every other set's text. Gives
    /// <see langword="null"/> when there's no fix (see the class remarks).
    /// </summary>
    private static TextFix? Fix(
        MemberDeclarationSyntax text,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (FindWordings(text) is not { IsEmpty: false } wordings)
            return null;

        if (text is MethodDeclarationSyntax method)
        {
            var parameters = method.ParameterList.Parameters;

            return FillIn(text, wordings, number => number < parameters.Count ? parameters[number].Identifier.ValueText : null, [], []) is { } filled
                ? new TextFix(new Dictionary<MemberDeclarationSyntax, MemberDeclarationSyntax> { [text] = filled }, Properties: [])
                : null;
        }

        var property = (PropertyDeclarationSyntax)text;
        var projectTexts = ProjectTexts.Of(semanticModel.Compilation);

        var fix = projectTexts.GetOrAddFix(property, () => ToMethods(property, semanticModel, projectTexts, cancellationToken));
        return fix;
    }

    /// <summary>
    /// A property and the same text of every other set of this assembly, each as a method, or <see langword="null"/>.
    /// </summary>
    private static TextFix? ToMethods(
        PropertyDeclarationSyntax property,
        SemanticModel semanticModel,
        ProjectTexts projectTexts,
        CancellationToken cancellationToken)
    {
        var compilation = semanticModel.Compilation;

        if (semanticModel.GetDeclaredSymbol(property, cancellationToken) is not { } symbol
            || FindLanguages(symbol, projectTexts, cancellationToken) is not var (languages, properties, implementsContractText)
            || ReadParameters(symbol, implementsContractText, languages) is not { } writeParameters)
        {
            return null;
        }

        var fixedTexts = new Dictionary<MemberDeclarationSyntax, MemberDeclarationSyntax>();

        // Every language or none, because a set that kept the property would no longer implement the contract.
        foreach (var language in languages)
        {
            var languageModel = language.SyntaxTree == property.SyntaxTree ? semanticModel : compilation.GetSemanticModel(language.SyntaxTree);
            var baseReads = FindBaseReads(language, properties, languageModel, cancellationToken);
            var parameters = writeParameters(language, languageModel);

            // A raw string keeps its placeholders, and a wording without any has none to fill in.
            if (ToMethod(language, FindWordings(language) ?? [], baseReads, parameters, languageModel, cancellationToken) is not { } fixedText)
                return null;

            fixedTexts.Add(language, fixedText);
        }

        // Last, because it reads every file of the project.
        var result = IsUsedAsProperty(properties, languages, projectTexts, semanticModel, cancellationToken)
            ? null
            : new TextFix(fixedTexts, properties);

        return result;
    }

    /// <summary>
    /// A property as a method with its placeholders filled in and its <paramref name="baseReads"/> passing the values
    /// on, or <see langword="null"/> when it can't become one.
    /// </summary>
    /// <param name="semanticModel">
    /// The model of the property's file, which tells which attributes a method can take.
    /// </param>
    private static MethodDeclarationSyntax? ToMethod(
        PropertyDeclarationSyntax property,
        ImmutableArray<ExpressionSyntax> wordings,
        ImmutableArray<MemberAccessExpressionSyntax> baseReads,
        ParameterListSyntax parameters,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var names = parameters.Parameters.Select(static parameter => parameter.Identifier.ValueText).ToArray();

        // A name the text already uses or declares, such as a field or a local, would bind to the parameter or clash
        // with it.
        if (CodeFixSupport.UsesName(property, names, except: property.Identifier))
            return null;

        // Read from the property as written, because the filled-in one has no semantic model. Filling in leaves the
        // attributes as they are.
        var methodCantTake = FindAttributesMethodCantTake(property, semanticModel, cancellationToken);

        return FillIn(property, wordings, number => number < names.Length ? names[number] : null, baseReads, names) is PropertyDeclarationSyntax filled
            ? ToMethod(RemoveAttributes(filled, methodCantTake), parameters)
            : null;
    }

    /// <summary>
    /// The attributes of a property that a method can't take, by the index of their list and their index in it.
    /// </summary>
    /// <remarks>
    /// <para>A method can't take:</para>
    /// <list type="bullet">
    /// <item>an attribute whose <see cref="AttributeUsageAttribute"/> leaves out methods, such as <c>[StringSyntax]</c>.</item>
    /// <item>an attribute of the property's field, as in <c>[field: NonSerialized]</c>, because a method has no field.</item>
    /// </list>
    /// </remarks>
    private static HashSet<(int List, int Attribute)> FindAttributesMethodCantTake(
        PropertyDeclarationSyntax property,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var found = new HashSet<(int List, int Attribute)>();

        for (var list = 0; list < property.AttributeLists.Count; list++)
        {
            var attributeList = property.AttributeLists[list];
            var isForProperty = attributeList.Target is null || attributeList.Target.Identifier.IsKind(SyntaxKind.PropertyKeyword);

            for (var attribute = 0; attribute < attributeList.Attributes.Count; attribute++)
                if (!isForProperty || !FitsMethod(attributeList.Attributes[attribute], semanticModel, cancellationToken))
                    found.Add((list, attribute));
        }

        return found;
    }

    /// <summary>
    /// Whether a method can take an attribute: its <see cref="AttributeUsageAttribute"/>, or that of a class it derives
    /// from, lists methods. An attribute without one, or one that doesn't bind, stays as it's written.
    /// </summary>
    private static bool FitsMethod(
        AttributeSyntax attribute,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol { ContainingType: var attributeClass })
            return true;

        for (var type = attributeClass; type is not null; type = type.BaseType)
        {
            foreach (var usage in type.GetAttributes())
            {
                if (usage.AttributeClass is { Name: nameof(AttributeUsageAttribute), ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true } }
                    && usage.ConstructorArguments is [{ Value: int validOn }, ..])
                {
                    return ((AttributeTargets)validOn).HasFlag(AttributeTargets.Method);
                }
            }
        }

        return true;
    }

    /// <summary>
    /// A property without some of its attributes (<see cref="FindAttributesMethodCantTake"/>). An attribute list
    /// without attributes left goes too, and its leading trivia, such as a doc comment, moves to the token after it.
    /// </summary>
    private static PropertyDeclarationSyntax RemoveAttributes(
        PropertyDeclarationSyntax property,
        HashSet<(int List, int Attribute)> removed)
    {
        if (removed.Count is 0)
            return property;

        var kept = new List<AttributeListSyntax>();
        var carried = SyntaxTriviaList.Empty;

        for (var list = 0; list < property.AttributeLists.Count; list++)
        {
            var attributeList = property.AttributeLists[list];
            var attributes = attributeList.Attributes;

            // From the last, so the indexes of the others stay.
            for (var attribute = attributes.Count - 1; attribute >= 0; attribute--)
                if (removed.Contains((list, attribute)))
                    attributes = attributes.RemoveAt(attribute);

            if (attributes.Count > 0)
            {
                // A method takes no target of a property.
                var keptList = attributeList.WithAttributes(attributes).WithTarget(null);
                kept.Add(keptList.WithLeadingTrivia(carried.AddRange(keptList.GetLeadingTrivia())));
                carried = SyntaxTriviaList.Empty;
                continue;
            }

            // A list on a line of its own leaves its indentation to the next line, which has its own.
            var leading = attributeList.GetLeadingTrivia();
            var endsLine = attributeList.GetTrailingTrivia().Any(SyntaxKind.EndOfLineTrivia);

            carried = carried.AddRange(endsLine ? WithoutIndentation(leading) : leading);
        }

        var result = property.WithAttributeLists(SyntaxFactory.List(kept));

        if (carried.Count is 0)
            return result;

        var next = result.Modifiers.Count > 0 ? result.Modifiers[0] : result.Type.GetFirstToken();
        result = result.ReplaceToken(next, next.WithLeadingTrivia(carried.AddRange(next.LeadingTrivia)));

        return result;
    }

    /// <summary>
    /// Leading trivia without the whitespace after its last line break, which indents the token it leads.
    /// </summary>
    private static SyntaxTriviaList WithoutIndentation(SyntaxTriviaList leading)
    {
        var count = leading.Count;

        while (count > 0 && leading[count - 1].IsKind(SyntaxKind.WhitespaceTrivia))
            count--;

        return SyntaxFactory.TriviaList(leading.Take(count));
    }

    /// <summary>
    /// The reads of the base set's text, as in <c>base.Greeting</c>, which become calls (<see cref="PassOn"/>).
    /// </summary>
    private static ImmutableArray<MemberAccessExpressionSyntax> FindBaseReads(
        PropertyDeclarationSyntax language,
        ImmutableHashSet<IPropertySymbol> properties,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var baseReads = language.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(access => access.Expression is BaseExpressionSyntax
                             && semanticModel.GetSymbolInfo(access, cancellationToken).Symbol is IPropertySymbol read
                             && properties.Contains(read.OriginalDefinition));

        return [.. baseReads];
    }

    /// <summary>
    /// Whether an identifier is a <c>base.Greeting</c> read inside one of the languages (<see cref="FindBaseReads"/>).
    /// </summary>
    private static bool IsReadOfBaseInLanguage(
        IdentifierNameSyntax identifier,
        ImmutableArray<PropertyDeclarationSyntax> languages)
    {
        var isReadOfBase = identifier.Parent is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } access
                           && access.Name == identifier
                           && languages.Any(language => language.SyntaxTree == access.SyntaxTree && language.Span.Contains(access.Span));

        return isReadOfBase;
    }

    /// <summary>
    /// Writes the parameter list for each language's method: the contract method's parameters, or one per placeholder
    /// number in any language. Gives <see langword="null"/> when the text takes no value.
    /// </summary>
    /// <param name="implementsContractText">Whether the properties implement a property of a contract.</param>
    /// <param name="languages">The text in every language (<see cref="FindLanguages"/>).</param>
    private static Func<PropertyDeclarationSyntax, SemanticModel, ParameterListSyntax>? ReadParameters(
        IPropertySymbol text,
        bool implementsContractText,
        ImmutableArray<PropertyDeclarationSyntax> languages)
    {
        // The contract already has a method, and this language still has a property.
        if (!implementsContractText && FindContractMethod(text) is { } method)
        {
            return (property, semanticModel) => ParameterList(method.Parameters.Select(parameter =>
                (Type(parameter.Type, property, semanticModel, AnnotationsEnabled(property, semanticModel)), parameter.Name)));
        }

        // One parameter per number up to the highest in any language, so Dutch with only {0} takes English's {1} too.
        var count = 0;

        // A raw string gets no fix, so it doesn't count.
        foreach (var language in languages)
            foreach (var wording in FindWordings(language) ?? [])
                FillIn(wording, Count);

        return count > 0
            ? (property, semanticModel) => ParameterList(Enumerable.Range(0, count).Select(number =>
                (AnnotationsEnabled(property, semanticModel) ? "object?" : "object", $"arg{number}")))
            : null;

        string Count(int number)
        {
            count = Math.Max(count, number + 1);
            return "_";
        }
    }

    private static bool AnnotationsEnabled(SyntaxNode at, SemanticModel semanticModel)
    {
        return semanticModel.GetNullableContext(at.SpanStart).AnnotationsEnabled();
    }

    /// <summary>
    /// The contract method with the text's name that returns a string, or <see langword="null"/>.
    /// </summary>
    private static IMethodSymbol? FindContractMethod(IPropertySymbol text)
    {
        foreach (var contract in text.ContainingType.AllInterfaces)
        {
            if (!PackageNames.IsContract(contract))
                continue;

            foreach (var member in contract.GetMembers(AnalyzerSupport.GetTextName(text)))
                if (member is IMethodSymbol { ReturnType.SpecialType: SpecialType.System_String } method)
                    return method;
        }

        return null;
    }

    /// <summary>
    /// The text in every set of this assembly, starting from one language's property: the implementations of the same
    /// contract text, explicit ones included, and the properties they override or are overridden by.
    /// </summary>
    /// <returns>
    /// The declarations, and whether they implement a contract text. <see langword="null"/> when one can't change:
    /// <list type="bullet">
    /// <item>a property of another assembly.</item>
    /// <item>a text of a contract the build doesn't generate here.</item>
    /// <item>a text of an enum member.</item>
    /// <item>a property not declared as a property, such as a record parameter.</item>
    /// <item>a partial property, whose two parts would each have to become a part of a method.</item>
    /// </list>
    /// </returns>
    private static (ImmutableArray<PropertyDeclarationSyntax> Languages, ImmutableHashSet<IPropertySymbol> Properties, bool ImplementsContractText)? FindLanguages(
        IPropertySymbol text,
        ProjectTexts projectTexts,
        CancellationToken cancellationToken)
    {
        var compilation = projectTexts.Compilation;
        var found = new HashSet<IPropertySymbol>(SymbolEqualityComparer.Default);
        var contractTexts = new HashSet<IPropertySymbol>(SymbolEqualityComparer.Default);
        var languages = ImmutableArray.CreateBuilder<PropertyDeclarationSyntax>();
        var pending = new Stack<IPropertySymbol>();

        pending.Push(text);

        while (pending.Count > 0)
        {
            var property = pending.Pop();

            if (!found.Add(property))
                continue;

            if (!IsOwn(property, compilation) || IsTextOfEnumMember(property) || property.DeclaringSyntaxReferences.IsEmpty)
                return null;

            foreach (var reference in property.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax(cancellationToken) is not PropertyDeclarationSyntax declaration || declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
                    return null;

                languages.Add(declaration);
            }

            if (property.OverriddenProperty is { } overridden)
                pending.Push(overridden);

            // Only derived classes can hold an override.
            foreach (var set in projectTexts.FindClassesDerivingFrom(property.ContainingType))
                foreach (var member in set.GetMembers(property.Name))
                    if (member is IPropertySymbol overriding && SymbolEqualityComparer.Default.Equals(overriding.OverriddenProperty, property))
                        pending.Push(overriding);

            foreach (var contractText in FindImplementedMembers(property))
            {
                var contract = contractText.ContainingType;

                if (!IsOwn(contract, compilation) || !PackageNames.IsGeneratedContract(contract))
                    return null;

                if (!contractTexts.Add(contractText))
                    continue;

                // A derived set implements the text through its base's property, so its own is found as an override.
                foreach (var set in projectTexts.FindClassesImplementing(contract))
                    if (set.FindImplementationForInterfaceMember(contractText) is IPropertySymbol implementation)
                        pending.Push(implementation);
            }
        }

        var result = (languages.ToImmutable(), ImmutableHashSet.CreateRange<IPropertySymbol>(SymbolEqualityComparer.Default, found), contractTexts.Count > 0);
        return result;
    }

    /// <summary>
    /// Whether project code uses one of the properties as a property of a set, which would stop compiling once it's a
    /// method.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A read through the contract or the generated class doesn't count where the compiler then points at the place
    /// that must pass the value: with an error where a string is needed, and with a warning where any value is taken
    /// (CS8974). Neither does a <c>base.Greeting</c> read in the text itself.
    /// </para>
    /// <para>These uses of the generated class do count, because they keep compiling but fail at run time:</para>
    /// <list type="bullet">
    /// <item><c>nameof(ShopLocalization.NameRequired)</c>.</item>
    /// <item>an attribute that reads the text as a resource (<see cref="ResourceNamedTexts"/>).</item>
    /// <item><c>ShopLocalization.GetTextByKey("Greeting")</c> with a constant key (<see cref="IsAskedForByKeyWithoutValues"/>).</item>
    /// <item>a read the compiler takes a method's name for without a word, as in <c>$"{ShopLocalization.Greeting}"</c>
    /// (<see cref="IsTakenAsMethodName"/>).</item>
    /// </list>
    /// </remarks>
    /// <param name="semanticModel">
    /// A model of the project's compilation that the caller has already, or <see langword="null"/>.
    /// </param>
    // Matches by name first, which binds nothing, and binds only the few names that match.
    private static bool IsUsedAsProperty(
        ImmutableHashSet<IPropertySymbol> properties,
        ImmutableArray<PropertyDeclarationSyntax> languages,
        ProjectTexts projectTexts,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        var models = new Dictionary<SyntaxTree, SemanticModel>();

        if (semanticModel is not null)
            models.Add(semanticModel.SyntaxTree, semanticModel);

        var generatedClasses = properties
            .SelectMany(FindImplementedMembers)
            .Select(ResourceNamedTexts.FindGeneratedClass)
            .OfType<INamedTypeSymbol>()
            .ToImmutableHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        var resourceNamed = ResourceNamedTexts.Of(projectTexts.Compilation);
        var names = properties.Select(AnalyzerSupport.GetTextName).ToImmutableHashSet(StringComparer.Ordinal);

        // So one pass over each file finds every name.
        foreach (var name in names)
            projectTexts.ExpectUsesOf(name);

        if (IsAskedForByKeyWithoutValues(names, generatedClasses, projectTexts, models, cancellationToken))
            return true;

        foreach (var name in names)
        {
            if (generatedClasses.Any(generatedClass => resourceNamed.IsNamed(generatedClass, name, cancellationToken)))
                return true;

            foreach (var identifier in projectTexts.FindUsesOf(name, cancellationToken))
            {
                if (IsReadOfBaseInLanguage(identifier, languages))
                    continue;

                if (!models.TryGetValue(identifier.SyntaxTree, out var model))
                    models.Add(identifier.SyntaxTree, model = projectTexts.Compilation.GetSemanticModel(identifier.SyntaxTree));

                if (model.GetSymbolInfo(identifier, cancellationToken).Symbol is not IPropertySymbol used)
                    continue;

                if (properties.Contains(used.OriginalDefinition)
                    || (used.IsStatic
                        && generatedClasses.Contains(used.ContainingType)
                        && (IsInNameof(identifier) || IsTakenAsMethodName(identifier, model, cancellationToken))))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether code of a project that depends on this one uses one of the properties a fix makes methods, as
    /// <see cref="IsUsedAsProperty"/> means. The build of this project doesn't see that code, such as an app's model
    /// whose <c>[Required]</c> names a text of its library as the error message.
    /// </summary>
    /// <param name="projectTexts">
    /// This project's, whose fixes so far give the names to search the other projects for.
    /// </param>
    private static async Task<bool> IsUsedInDependentProjectsAsync(
        Project project,
        ProjectTexts projectTexts,
        TextFix fix,
        CancellationToken cancellationToken)
    {
        if (fix.Properties.IsEmpty)
            return false;

        var solution = project.Solution;

        foreach (var dependentId in solution.GetProjectDependencyGraph().GetProjectsThatTransitivelyDependOnThisProject(project.Id))
        {
            if (solution.GetProject(dependentId) is not { Language: LanguageNames.CSharp } dependent
                || await dependent.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not { } compilation)
            {
                continue;
            }

            // As that project sees them, which are the same symbols where it references this one by its compilation.
            var properties = fix.Properties
                .SelectMany(property => SymbolFinder.FindSimilarSymbols(property, compilation, cancellationToken))
                .ToImmutableHashSet<IPropertySymbol>(SymbolEqualityComparer.Default);

            if (properties.IsEmpty)
                continue;

            // So one pass over each of its files finds the names of every text "Fix all" asks about.
            var dependentTexts = ProjectTexts.Of(compilation);

            foreach (var name in projectTexts.GetNamesOfFixes())
                dependentTexts.ExpectUsesOf(name);

            // A base read of this project's languages can't stand in another project.
            if (IsUsedAsProperty(properties, languages: [], dependentTexts, semanticModel: null, cancellationToken))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether code gets one of the texts by a constant key without values, as in
    /// <c>ShopLocalization.GetTextByKey("Greeting")</c>, which would throw once the text takes values.
    /// </summary>
    private static bool IsAskedForByKeyWithoutValues(
        ImmutableHashSet<string> names,
        ImmutableHashSet<INamedTypeSymbol> generatedClasses,
        ProjectTexts projectTexts,
        Dictionary<SyntaxTree, SemanticModel> models,
        CancellationToken cancellationToken)
    {
        foreach (var identifier in projectTexts.FindUsesOf(LocalizationSetsAnalysis.GetName, cancellationToken))
        {
            // Called by its simple name or after the class name.
            var invocation = identifier.Parent is MemberAccessExpressionSyntax access && access.Name == identifier
                ? access.Parent as InvocationExpressionSyntax
                : identifier.Parent as InvocationExpressionSyntax;

            if (invocation?.ArgumentList.Arguments is not [var key])
                continue;

            if (!models.TryGetValue(identifier.SyntaxTree, out var model))
                models.Add(identifier.SyntaxTree, model = projectTexts.Compilation.GetSemanticModel(identifier.SyntaxTree));

            if (model.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol method
                && generatedClasses.Contains(method.ContainingType)
                && model.GetConstantValue(key.Expression, cancellationToken) is { HasValue: true, Value: string name }
                && names.Contains(name))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInNameof(IdentifierNameSyntax identifier)
    {
        for (var node = identifier.Parent; node is ExpressionSyntax or ArgumentSyntax or ArgumentListSyntax; node = node.Parent)
            if (node is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
                return true;

        return false;
    }

    /// <summary>
    /// Whether a read of a text of the generated class would go on compiling once the text is a method, without an
    /// error or a warning. Users would then see the name of a type, such as
    /// <c>System.Func`2[System.Object,System.String]</c>, in place of the wording.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The name of a method without a call is a delegate, and the compiler takes a delegate for a value in these places
    /// without a word:
    /// </para>
    /// <list type="bullet">
    /// <item>a value of an interpolated string, as in <c>$"{ShopLocalization.Greeting}"</c>.</item>
    /// <item>the value of a local declared with <see langword="var"/>, and an element of <c>new[] { ... }</c>.</item>
    /// <item>a cast to <see cref="object"/> or to <see cref="Delegate"/>.</item>
    /// <item>an argument of a parameter that takes any delegate, as Razor passes the value of an attribute, or of one
    /// whose type the compiler infers from the argument alone (<see cref="TakesAnyDelegate"/>).</item>
    /// </list>
    /// <para>
    /// Everywhere else the compiler reports the read: an error where a string is needed, and warning CS8974 where an
    /// <see cref="object"/> is taken, as in <c>Console.WriteLine(ShopLocalization.Greeting)</c>.
    /// </para>
    /// </remarks>
    private static bool IsTakenAsMethodName(
        IdentifierNameSyntax identifier,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        // The read as a whole: ShopLocalization.Greeting, also inside brackets or before a '!'.
        ExpressionSyntax read = identifier;

        while ((read.Parent is MemberAccessExpressionSyntax { Name: var name } && name == read)
               || read.Parent is ParenthesizedExpressionSyntax
               || read.Parent is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
        {
            read = (ExpressionSyntax)read.Parent;
        }

        var isTakenAsMethodName = read.Parent switch
        {
            InterpolationSyntax => true,
            EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type.IsVar: true } } } => true,
            InitializerExpressionSyntax { Parent: ImplicitArrayCreationExpressionSyntax } => true,
            CastExpressionSyntax cast => IsObjectOrAnyDelegate(model.GetTypeInfo(cast.Type, cancellationToken).Type),
            ArgumentSyntax argument => TakesAnyDelegate(argument, model, cancellationToken),
            _ => false,
        };

        return isTakenAsMethodName;
    }

    /// <summary>
    /// Whether the method an argument is passed to, or another one of that name, takes any delegate in its place:
    /// a <see cref="Delegate"/>, or a value of a type the compiler infers from this argument alone, as the
    /// <c>T</c> of <c>Task.FromResult&lt;T&gt;(T)</c>.
    /// </summary>
    /// <remarks>
    /// Every method of the name counts, because the compiler chooses again once the argument is no string. So
    /// Razor's <c>AddAttribute</c> counts, which takes a string and also a <see cref="MulticastDelegate"/>.
    /// </remarks>
    private static bool TakesAnyDelegate(
        ArgumentSyntax argument,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        if (argument.Parent is not ArgumentListSyntax { Parent: ExpressionSyntax call } arguments
            || model.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol called)
        {
            return false;
        }

        // An extension method called on a value is declared with that value as its first parameter.
        var declared = called.ReducedFrom ?? called;
        var isReduced = called.ReducedFrom is not null;
        var index = arguments.Arguments.IndexOf(argument) + (isReduced ? 1 : 0);
        var parameterName = argument.NameColon?.Name.Identifier.ValueText;

        // Type arguments written out leave the compiler nothing to infer.
        var infersTypes = call is not InvocationExpressionSyntax { Expression: GenericNameSyntax or MemberAccessExpressionSyntax { Name: GenericNameSyntax } };

        var candidates = declared.MethodKind is MethodKind.Constructor
            ? declared.ContainingType.InstanceConstructors
            : declared.ContainingType.GetMembers(declared.Name).OfType<IMethodSymbol>();

        foreach (var candidate in candidates)
        {
            var definition = candidate.OriginalDefinition;

            if (isReduced && !definition.IsExtensionMethod)
                continue;

            var parameter = parameterName is not null
                ? definition.Parameters.FirstOrDefault(parameter => String.Equals(parameter.Name, parameterName, StringComparison.Ordinal))
                : index < definition.Parameters.Length
                    ? definition.Parameters[index]
                    : definition.Parameters.LastOrDefault() is { IsParams: true } last ? last : null;

            if (parameter is null)
                continue;

            var type = GetTypeOfArgument(parameter);

            if (IsAnyDelegate(type))
                return true;

            // Inferred from this argument alone. With the type in a second parameter, as in Equal<T>(T, T), a string
            // there makes the read an error.
            if (infersTypes
                && type is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method }
                && definition.Parameters.Count(other => SymbolEqualityComparer.Default.Equals(GetTypeOfArgument(other), type)) is 1)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The type an argument of a parameter has: its type, or the element type of a <see langword="params"/> array.
    /// </summary>
    private static ITypeSymbol GetTypeOfArgument(IParameterSymbol parameter)
    {
        var type = parameter is { IsParams: true, Type: IArrayTypeSymbol array } ? array.ElementType : parameter.Type;
        return type;
    }

    private static bool IsObjectOrAnyDelegate(ITypeSymbol? type)
    {
        var isObjectOrAnyDelegate = type is { SpecialType: SpecialType.System_Object } or { TypeKind: TypeKind.Dynamic } || IsAnyDelegate(type);
        return isObjectOrAnyDelegate;
    }

    /// <summary>
    /// Whether a type is <see cref="Delegate"/> or <see cref="MulticastDelegate"/>, which every method's name converts
    /// to.
    /// </summary>
    private static bool IsAnyDelegate(ITypeSymbol? type)
    {
        var isAnyDelegate = type is { SpecialType: SpecialType.System_Delegate or SpecialType.System_MulticastDelegate };
        return isAnyDelegate;
    }

    /// <summary>
    /// The interface properties a property implements, explicitly or implicitly.
    /// </summary>
    private static IEnumerable<IPropertySymbol> FindImplementedMembers(IPropertySymbol property)
    {
        if (!property.ExplicitInterfaceImplementations.IsEmpty)
            return property.ExplicitInterfaceImplementations;

        var set = property.ContainingType;

        var result = set.AllInterfaces
            .SelectMany(@interface => @interface.GetMembers(property.Name).OfType<IPropertySymbol>())
            .Where(member => SymbolEqualityComparer.Default.Equals(set.FindImplementationForInterfaceMember(member), property));

        return result;
    }

    /// <summary>
    /// Whether a property is an enum member's text in a set that lists <c>IEnumLocalizationSet&lt;TEnum&gt;</c>. It stays
    /// a property, because the contract takes it from the enum.
    /// </summary>
    private static bool IsTextOfEnumMember(IPropertySymbol property)
    {
        var name = AnalyzerSupport.GetTextName(property);

        var isTextOfMember = property.ContainingType.AllInterfaces.Any(@interface => PackageNames.IsLocalizationSetOfEnum(@interface)
            && @interface.TypeArguments[0] is INamedTypeSymbol { TypeKind: TypeKind.Enum } @enum
            && @enum.GetMembers(name).OfType<IFieldSymbol>().Any());

        return isTextOfMember;
    }

    /// <summary>
    /// Whether a symbol is declared in the assembly being fixed, and not in a referenced project.
    /// </summary>
    private static bool IsOwn(ISymbol symbol, Compilation compilation)
    {
        return SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, compilation.Assembly);
    }

    private static string Type(ITypeSymbol type, SyntaxNode at, SemanticModel semanticModel, bool annotationsEnabled)
    {
        var format = annotationsEnabled
            ? SymbolDisplayFormat.MinimallyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier)
            : SymbolDisplayFormat.MinimallyQualifiedFormat;

        var result = type.ToMinimalDisplayString(semanticModel, at.SpanStart, format);
        return result;
    }

    private static ParameterListSyntax ParameterList(IEnumerable<(string Type, string Name)> parameters)
    {
        var written = String.Join(", ", parameters.Select(static parameter => $"{parameter.Type} {Escape(parameter.Name)}"));
        var result = SyntaxFactory.ParseParameterList($"({written})");
        return result;
    }

    /// <summary>
    /// Prefixes a keyword with <c>@</c>.
    /// </summary>
    private static string Escape(string name)
    {
        var result = SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None ? name : "@" + name;
        return result;
    }

    /// <summary>
    /// The strings of a text that hold a placeholder, as the analyzer reads them (<see cref="WrittenWording"/>). Gives
    /// <see langword="null"/> when one is a raw string.
    /// </summary>
    // Leaves out a string passed to a method, because the method may fill it in.
    private static ImmutableArray<ExpressionSyntax>? FindWordings(MemberDeclarationSyntax text)
    {
        var wordings = ImmutableArray.CreateBuilder<ExpressionSyntax>();

        foreach (var written in WrittenWording.FindStrings(text))
        {
            if (Placeholder.Find(WrittenWording.Read(written)) is null)
                continue;

            // The whole interpolated string, for a placeholder in its text.
            var wording = written is InterpolatedStringTextSyntax ? written.Parent as InterpolatedStringExpressionSyntax : written as ExpressionSyntax;

            if (wording is null || wordings.Contains(wording))
                continue;

            if (IsRaw(wording))
                return null;

            wordings.Add(wording);
        }

        return wordings.ToImmutable();
    }

    private static bool IsRaw(ExpressionSyntax wording)
    {
        var start = wording switch
        {
            LiteralExpressionSyntax literal => literal.Token,
            InterpolatedStringExpressionSyntax interpolated => interpolated.StringStartToken,
            _ => default,
        };

        var isRaw = start.Kind() is SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken
            or SyntaxKind.InterpolatedSingleLineRawStringStartToken or SyntaxKind.InterpolatedMultiLineRawStringStartToken;

        return isRaw;
    }

    /// <summary>
    /// The text with its wordings filled in (<see cref="FillIn(ExpressionSyntax, Func{int, string?})"/>) and its
    /// <paramref name="baseReads"/> passing <paramref name="arguments"/> on. Gives <see langword="null"/> when a
    /// placeholder has no parameter.
    /// </summary>
    private static MemberDeclarationSyntax? FillIn(
        MemberDeclarationSyntax text,
        ImmutableArray<ExpressionSyntax> wordings,
        Func<int, string?> name,
        ImmutableArray<MemberAccessExpressionSyntax> baseReads,
        IReadOnlyList<string> arguments)
    {
        // Checked on the wordings as written, because filling in a nested wording doesn't change the outer one's text.
        if (wordings.Any(wording => FillIn(wording, name) is null))
            return null;

        // Each from its changed node, so a nested wording or base read changes too, as in
        // $"Hey {{0}}{(more ? " and {1}" : "")}".
        var result = text.ReplaceNodes(
            wordings.Cast<SyntaxNode>().Concat(baseReads),
            (original, changed) => original is MemberAccessExpressionSyntax
                ? PassOn((ExpressionSyntax)changed, arguments)
                : SyntaxFactory.ParseExpression(FillIn((ExpressionSyntax)changed, name)!).WithTriviaFrom(original));

        return result;
    }

    /// <summary>
    /// <c>base.Greeting</c> becomes <c>base.Greeting(arg0)</c>.
    /// </summary>
    private static InvocationExpressionSyntax PassOn(ExpressionSyntax read, IReadOnlyList<string> arguments)
    {
        var argumentList = SyntaxFactory.ParseArgumentList($"({String.Join(", ", arguments.Select(Escape))})");

        var result = SyntaxFactory.InvocationExpression(read.WithoutTrailingTrivia(), argumentList).WithTrailingTrivia(read.GetTrailingTrivia());
        return result;
    }

    /// <summary>
    /// A wording as an interpolated string: <c>"Hey, {0}!"</c> becomes <c>$"Hey, {arg0}!"</c>, with other braces
    /// doubled. Gives <see langword="null"/> when a placeholder has no parameter, or the closing quote is missing.
    /// </summary>
    private static string? FillIn(ExpressionSyntax wording, Func<int, string?> name)
    {
        if (wording is LiteralExpressionSyntax literal)
        {
            // Without its closing quote, the string runs to the end of the line, and its last character is text.
            if (literal.Token.ContainsDiagnostics)
                return null;

            var written = literal.Token.Text;
            var start = written.StartsWith("@", StringComparison.Ordinal) ? "@\"" : "\"";

            return FillIn(written.Substring(start.Length, written.Length - start.Length - 1), bracesWrittenTwice: false, name) is { } filled
                ? $"${start}{filled}\""
                : null;
        }

        var interpolated = (InterpolatedStringExpressionSyntax)wording;

        if (interpolated.StringEndToken.IsMissing)
            return null;

        var builder = new StringBuilder(interpolated.StringStartToken.Text);

        foreach (var content in interpolated.Contents)
        {
            if (content is not InterpolatedStringTextSyntax part)
            {
                builder.Append(content.ToFullString());
                continue;
            }

            if (FillIn(part.TextToken.Text, bracesWrittenTwice: true, name) is not { } filled)
                return null;

            builder.Append(filled);
        }

        var result = builder.Append(interpolated.StringEndToken.Text).ToString();
        return result;
    }

    /// <summary>
    /// Source text with an interpolation in place of each placeholder (<see cref="Placeholder.Read"/>) and every other
    /// brace doubled, so the wording shows the same text around the values.
    /// </summary>
    /// <param name="written">The source text, without quotes.</param>
    /// <param name="bracesWrittenTwice">Whether a literal brace is written twice, as in an interpolated string.</param>
    /// <param name="name">The parameter for a placeholder number, or <see langword="null"/>.</param>
    private static string? FillIn(string written, bool bracesWrittenTwice, Func<int, string?> name)
    {
        var filled = new StringBuilder(written.Length + 8);
        var width = bracesWrittenTwice ? 2 : 1;

        for (var i = 0; i < written.Length;)
        {
            var character = written[i];

            if (character is not ('{' or '}'))
            {
                filled.Append(character);
                i++;
                continue;
            }

            // Two braces the wording shows, which hold no placeholder, as in {{0}}.
            if (Placeholder.IsEscapedBrace(written, i, width))
            {
                filled.Append(character, 4);
                i += 2 * width;
                continue;
            }

            if (character is '{' && Placeholder.Read(written, i, width) is var (number, alignmentAndFormat, end))
            {
                if (name(number) is not { } parameter)
                    return null;

                filled.Append('{').Append(Escape(parameter)).Append(alignmentAndFormat).Append('}');
                i = end;
                continue;
            }

            // A literal brace.
            filled.Append(character, 2);
            i += IsRun(written, i, character, width) ? width : 1;
        }

        return filled.ToString();
    }

    private static bool IsRun(string written, int start, char character, int width)
    {
        for (var i = start; i < start + width; i++)
            if (i >= written.Length || written[i] != character)
                return false;

        return true;
    }

    /// <summary>
    /// The property as a method with the body of the property or its getter. Gives <see langword="null"/> for a
    /// property with a setter, or one the constructor assigns.
    /// </summary>
    /// <remarks>
    /// A comment in a part the method has no place for, as in <c>{ get; /* keep */ }</c>, moves to the end of the
    /// method. A directive there gives <see langword="null"/>, because it can't move.
    /// </remarks>
    private static MethodDeclarationSyntax? ToMethod(PropertyDeclarationSyntax property, ParameterListSyntax parameters)
    {
        var method = SyntaxFactory.MethodDeclaration(
            property.AttributeLists,
            property.Modifiers,
            property.Type,
            property.ExplicitInterfaceSpecifier,
            property.Identifier.WithTrailingTrivia(),
            typeParameterList: null,
            parameters,
            SyntaxFactory.List<TypeParameterConstraintClauseSyntax>(),
            body: null,
            expressionBody: null);

        // public string Greeting => "Hey, {0}!";
        if (property.ExpressionBody is { } expressionBody)
        {
            return method
                .WithParameterList(parameters.WithTrailingTrivia(property.Identifier.TrailingTrivia))
                .WithExpressionBody(expressionBody)
                .WithSemicolonToken(property.SemicolonToken);
        }

        if (property.AccessorList is not { Accessors: [{ Keyword.RawKind: (int)SyntaxKind.GetKeyword } getter] })
            return null;

        // public string Greeting { get; } = "Hey, {0}!";
        if (property.Initializer is { } initializer)
        {
            return getter is { Body: null, ExpressionBody: null }
                   && WithMovedComments(property, initializer.Value.Span, property.SemicolonToken.TrailingTrivia) is { } initializerTrailing
                ? Arrow(method, initializer.Value, initializerTrailing)
                : null;
        }

        // public abstract string Greeting { get; }
        if (getter is { Body: null, ExpressionBody: null })
        {
            return property.Modifiers.Any(SyntaxKind.AbstractKeyword)
                   && WithMovedComments(property, kept: null, property.GetTrailingTrivia()) is { } abstractTrailing
                ? method.WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(abstractTrailing))
                : null;
        }

        // public string Greeting { get => "Hey, {0}!"; }
        if (getter.ExpressionBody is { } getterExpressionBody)
        {
            var expression = getterExpressionBody.Expression;

            return WithMovedComments(property, expression.Span, property.GetTrailingTrivia()) is { } getterTrailing
                ? Arrow(method, expression, getterTrailing)
                : null;
        }

        // public string Greeting { get { return "Hey, {0}!"; } }. The block keeps the line break before it, or the
        // space, and moves out to where the property starts.
        if (getter.Body is not { } body
            || WithMovedComments(property, TextSpan.FromBounds(getter.Keyword.Span.End, body.Span.End), property.GetTrailingTrivia()) is not { } bodyTrailing)
        {
            return null;
        }

        var block = Reindent(body, from: FindIndentation(body, body.SpanStart), to: FindIndentation(property, property.SpanStart));

        var result = method
            .WithParameterList(parameters.WithTrailingTrivia(getter.Keyword.TrailingTrivia))
            .WithBody(block.WithTrailingTrivia(bodyTrailing));

        return result;
    }

    /// <summary>
    /// The trailing trivia of the method: the comments that stood where the method has no place for them, each after a
    /// space, before <paramref name="trailing"/>. Gives <see langword="null"/> when a directive stood there.
    /// </summary>
    /// <param name="kept">
    /// The part after the property's name that the method keeps with its trivia, or <see langword="null"/>.
    /// </param>
    /// <param name="trailing">The trailing trivia of the property's last token, which the method keeps.</param>
    // Such as the comment in { get; /* keep */ } = "Hey, {0}!", or one between the braces of a getter's block and those
    // of the property.
    private static SyntaxTriviaList? WithMovedComments(
        PropertyDeclarationSyntax property,
        TextSpan? kept,
        SyntaxTriviaList trailing)
    {
        var moved = new List<SyntaxTrivia>();
        var start = property.Identifier.Span.End;
        var endsLine = false;

        foreach (var trivia in property.DescendantTrivia())
        {
            if (trivia.SpanStart < start || trivia.Span.End > property.Span.End || kept?.Contains(trivia.Span) is true)
                continue;

            switch (trivia.Kind())
            {
                case SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia:
                    break;
                case SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia:
                    moved.Add(SyntaxFactory.Space);
                    moved.Add(trivia);
                    endsLine = trivia.IsKind(SyntaxKind.SingleLineCommentTrivia);
                    break;
                default:
                    return null;
            }
        }

        if (moved.Count is 0)
            return trailing;

        // A comment to the end of the line needs a line break before the next token.
        if (endsLine && !trailing.Any(SyntaxKind.EndOfLineTrivia))
            moved.Add(property.DescendantTrivia().First(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)));

        return SyntaxFactory.TriviaList(moved.Concat(trailing));
    }

    /// <summary>
    /// The whitespace that starts the line of a position in a node's file.
    /// </summary>
    private static string FindIndentation(SyntaxNode node, int position)
    {
        var text = node.SyntaxTree.GetText();
        var start = text.Lines.GetLineFromPosition(position).Start;
        var end = start;

        while (end < position && text[end] is (' ' or '\t'))
            end++;

        return text.ToString(TextSpan.FromBounds(start, end));
    }

    /// <summary>
    /// A block with each line that starts with the indentation <paramref name="from"/> indented by
    /// <paramref name="to"/> instead. Only the block changes, which a formatter wouldn't promise.
    /// </summary>
    private static BlockSyntax Reindent(BlockSyntax block, string from, string to)
    {
        if (String.Equals(from, to, StringComparison.Ordinal))
            return block;

        var text = block.SyntaxTree.GetText();

        var indentations = block.DescendantTrivia().Where(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                                                                    && text.Lines.GetLineFromPosition(trivia.SpanStart).Start == trivia.SpanStart
                                                                    && trivia.ToString().StartsWith(from, StringComparison.Ordinal));

        var result = block.ReplaceTrivia(indentations, (original, _) => SyntaxFactory.Whitespace(to + original.ToString().Substring(from.Length)));
        return result;
    }

    private static MethodDeclarationSyntax Arrow(
        MethodDeclarationSyntax method,
        ExpressionSyntax expression,
        SyntaxTriviaList trailingTrivia)
    {
        var arrow = SyntaxFactory.ArrowExpressionClause(
            SyntaxFactory.Token(SyntaxKind.EqualsGreaterThanToken).WithTrailingTrivia(SyntaxFactory.Space),
            expression.WithoutTrivia());

        var result = method
            .WithParameterList(method.ParameterList.WithTrailingTrivia(SyntaxFactory.Space))
            .WithExpressionBody(arrow)
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(trailingTrivia));

        return result;
    }

    /// <summary>
    /// The texts a fix replaces, with their replacements, and the properties it makes methods. Code of a project that
    /// depends on this one may still use those (<see cref="IsUsedInDependentProjectsAsync"/>).
    /// </summary>
    private sealed record TextFix(
        Dictionary<MemberDeclarationSyntax, MemberDeclarationSyntax> Replacements,
        ImmutableHashSet<IPropertySymbol> Properties);
}
