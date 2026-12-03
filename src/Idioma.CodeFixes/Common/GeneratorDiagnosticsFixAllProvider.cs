using System.Collections.Concurrent;
using CodeChops.Idioma.Generators;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace CodeChops.Idioma.CodeFixes;

/// <summary>
/// A "Fix all" for a code the source generator reports. It hands another "Fix all" the diagnostics of its scope, which
/// it finds by running the generator.
/// </summary>
/// <remarks>
/// An IDE finds the diagnostics of a "Fix all" by asking its analyzers for the code, and a generator is none. So it
/// offers "Fix all" for a generator's code, hands it no diagnostics, and the fix changes nothing. This one doesn't read
/// what the IDE hands it.
/// </remarks>
/// <param name="inner">The "Fix all" that fixes the diagnostics.</param>
internal sealed class GeneratorDiagnosticsFixAllProvider(FixAllProvider inner) : FixAllProvider
{
    /// <summary>
    /// Fixes each diagnostic by itself and merges the changes, as the batch fixer does.
    /// </summary>
    public static GeneratorDiagnosticsFixAllProvider Batch { get; } = new(WellKnownFixAllProviders.BatchFixer);

    // No scope smaller than a file, such as the containing type, which the batch fixer has too. Such a scope needs
    // the span it started from, and a diagnostic of the generator lies on a whole class anyway.
    public override IEnumerable<FixAllScope> GetSupportedFixAllScopes()
    {
        return inner.GetSupportedFixAllScopes().Where(static scope => scope is FixAllScope.Document or FixAllScope.Project or FixAllScope.Solution);
    }

    public override Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
    {
        var diagnostics = new GeneratorDiagnostics(fixAllContext.DiagnosticIds);

        var context = fixAllContext.Document is { } document
            ? new FixAllContext(document, fixAllContext.CodeFixProvider, fixAllContext.Scope, fixAllContext.CodeActionEquivalenceKey, fixAllContext.DiagnosticIds, diagnostics, fixAllContext.CancellationToken)
            : new FixAllContext(fixAllContext.Project, fixAllContext.CodeFixProvider, fixAllContext.Scope, fixAllContext.CodeActionEquivalenceKey, fixAllContext.DiagnosticIds, diagnostics, fixAllContext.CancellationToken);

        return inner.GetFixAsync(context);
    }

    /// <summary>
    /// Whether a generator of this package wrote the tree. An IDE and a build both file a generated tree under the
    /// generator's assembly and then its type, as in
    /// <c>CodeChops.Idioma.Generators/CodeChops.Idioma.Generators.LocalizationGenerator/ShopLocalization.g.cs</c>.
    /// </summary>
    internal static bool IsWrittenByGenerator(SyntaxTree tree)
    {
        var assembly = typeof(LocalizationGenerator).Assembly.GetName().Name!;
        var folders = tree.FilePath.Split('/', '\\');

        for (var index = 0; index < folders.Length - 2; index++)
        {
            if (String.Equals(folders[index], assembly, StringComparison.Ordinal) && folders[index + 1].StartsWith($"{assembly}.", StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    /// The diagnostics of the generator for each project, found by running it once per project.
    /// </summary>
    private sealed class GeneratorDiagnostics(ImmutableHashSet<string> diagnosticIds) : FixAllContext.DiagnosticProvider
    {
        private readonly ConcurrentDictionary<ProjectId, Task<ImmutableArray<Diagnostic>>> byProject = new();

        public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
        {
            var tree = await document.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false);
            var diagnostics = await this.GetAsync(document.Project, cancellationToken).ConfigureAwait(false);

            return diagnostics.Where(diagnostic => diagnostic.Location.SourceTree is { } reported && reported == tree);
        }

        public override async Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken)
        {
            var diagnostics = await this.GetAsync(project, cancellationToken).ConfigureAwait(false);

            return diagnostics.Where(static diagnostic => !diagnostic.Location.IsInSource);
        }

        public override async Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken)
        {
            var diagnostics = await this.GetAsync(project, cancellationToken).ConfigureAwait(false);

            return diagnostics;
        }

        private Task<ImmutableArray<Diagnostic>> GetAsync(Project project, CancellationToken cancellationToken)
        {
            return this.byProject.GetOrAdd(project.Id, _ => this.RunAsync(project, cancellationToken));
        }

        /// <summary>
        /// Runs the generator over the project as a build does: over the code the generators didn't write, with the
        /// project's options, such as the MSBuild properties the generator reads.
        /// </summary>
        private async Task<ImmutableArray<Diagnostic>> RunAsync(Project project, CancellationToken cancellationToken)
        {
            if (await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false) is not { } compilation)
                return [];

            var handWritten = compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(IsWrittenByGenerator));

            var driver = CSharpGeneratorDriver.Create(
                [new LocalizationGenerator().AsSourceGenerator()],
                parseOptions: project.ParseOptions as CSharpParseOptions,
                optionsProvider: project.AnalyzerOptions.AnalyzerConfigOptionsProvider);

            var result = driver.RunGenerators(handWritten, cancellationToken).GetRunResult();

            return [.. result.Diagnostics.Where(diagnostic => !diagnostic.IsSuppressed && diagnosticIds.Contains(diagnostic.Id))];
        }
    }
}
