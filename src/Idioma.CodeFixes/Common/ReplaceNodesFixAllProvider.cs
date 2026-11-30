using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace CodeChops.Idioma.CodeFixes;

/// <summary>
/// Applies a fix that replaces nodes, possibly in other documents, to every diagnostic in the scope at once. Each node
/// changes once, however many diagnostics ask for it.
/// </summary>
/// <param name="prepare">
/// Called for every diagnostic before the first fix, so a fix that reads the whole project reads it once.
/// </param>
/// <param name="findStart">
/// The node a diagnostic's fix starts from. A diagnostic whose start node was already replaced is skipped.
/// </param>
/// <param name="merge">
/// Combines an earlier and a later replacement of the same node. Without it, the first replacement stands.
/// </param>
/// <param name="isApplicableAsync">
/// Whether a diagnostic's fix may be applied, asked once every fix is known. It's for a check that reads other projects
/// of the solution, which a light bulb leaves until its fix is chosen. Without it, every fix is applied.
/// </param>
// Not the batch fixer, because two diagnostics of one text change the same nodes.
internal sealed class ReplaceNodesFixAllProvider<TNode>(
    string title,
    string equivalenceKey,
    ReplaceNodesFixAllProvider<TNode>.Fix fix,
    Action<SyntaxNode, SemanticModel, Diagnostic>? prepare = null,
    Func<SyntaxNode, Diagnostic, TNode?>? findStart = null,
    Func<TNode, TNode, TNode>? merge = null,
    ReplaceNodesFixAllProvider<TNode>.IsApplicable? isApplicableAsync = null) : FixAllProvider
    where TNode : SyntaxNode
{
    /// <summary>
    /// The nodes a diagnostic's fix replaces, with their replacements, or <see langword="null"/> when there's no fix.
    /// </summary>
    public delegate Dictionary<TNode, TNode>? Fix(
        SyntaxNode root,
        SemanticModel semanticModel,
        Diagnostic diagnostic,
        CancellationToken cancellationToken);

    /// <summary>
    /// Whether the fix of a diagnostic in a project may be applied.
    /// </summary>
    public delegate Task<bool> IsApplicable(
        Project project,
        SyntaxNode root,
        SemanticModel semanticModel,
        Diagnostic diagnostic,
        CancellationToken cancellationToken);

    public override IEnumerable<FixAllScope> GetSupportedFixAllScopes()
    {
        return [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution];
    }

    public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
    {
        var cancellationToken = fixAllContext.CancellationToken;
        var found = new List<(Project Project, SyntaxNode Root, SemanticModel SemanticModel, Diagnostic Diagnostic)>();

        foreach (var (project, diagnostics) in await CodeFixSupport.GetFixAllDiagnosticsAsync(fixAllContext).ConfigureAwait(false))
        {
            foreach (var diagnostic in diagnostics)
            {
                if (CodeFixSupport.FindDocument(project, diagnostic) is { } document
                    && await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is { } root
                    && await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false) is { } semanticModel)
                {
                    found.Add((project, root, semanticModel, diagnostic));
                }
            }
        }

        if (prepare is not null)
        {
            foreach (var (_, root, semanticModel, diagnostic) in found)
                prepare(root, semanticModel, diagnostic);
        }

        // Every fix first, so the check of the first knows what the others change.
        var fixes = new List<(Project Project, SyntaxNode Root, SemanticModel SemanticModel, Diagnostic Diagnostic, Dictionary<TNode, TNode> Nodes)>();
        var changed = new HashSet<TNode>();

        foreach (var (project, root, semanticModel, diagnostic) in found)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (findStart?.Invoke(root, diagnostic) is { } start && changed.Contains(start))
                continue;

            if (fix(root, semanticModel, diagnostic, cancellationToken) is not { } nodes)
                continue;

            changed.UnionWith(nodes.Keys);
            fixes.Add((project, root, semanticModel, diagnostic, nodes));
        }

        var replaced = new Dictionary<TNode, TNode>();

        foreach (var (project, root, semanticModel, diagnostic, nodes) in fixes)
        {
            if (isApplicableAsync is not null && !await isApplicableAsync(project, root, semanticModel, diagnostic, cancellationToken).ConfigureAwait(false))
                continue;

            foreach (var node in nodes)
            {
                if (!replaced.TryGetValue(node.Key, out var earlier))
                    replaced.Add(node.Key, node.Value);
                else if (merge is not null)
                    replaced[node.Key] = merge(earlier, node.Value);
            }
        }

        var result = replaced.Count is 0
            ? null
            : CodeAction.Create(title, token => CodeFixSupport.ReplaceNodesAsync(fixAllContext.Solution, replaced.Keys, node => replaced[node], token), equivalenceKey);

        return result;
    }
}
