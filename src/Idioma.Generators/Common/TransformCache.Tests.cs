using System.Collections.Immutable;
using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Tests.TestHelpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// Tests for <see cref="TransformCache"/>: a driver carried across edits, as an IDE runs one, gives what a cold run over
/// a fresh parse of the same files gives, and reads again only what an edit can have changed.
/// </summary>
public sealed class TransformCacheTests
{
    #region Fixture
    private const string English = """
        using CodeChops.Idioma;

        [assembly: SupportedLanguages("en", "nl", "en-GB")]

        namespace TestApp;

        public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
        {
            public virtual string Cart => "Cart";
            public virtual string Greeting(string name) => $"Hello, {name}!";
        }
        """;

    private const string Dutch = """
        using CodeChops.Idioma;

        namespace TestApp;

        public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
        {
            public string Cart => "Winkelwagen";
            public string Greeting(string name) => $"Hallo, {name}!";
        }
        """;

    private const string British = """
        namespace TestApp;

        public sealed class ShopLocalizationEnGb : ShopLocalizationEn
        {
        }
        """;

    private const string Plain = """
        namespace TestApp;

        public static class Plain
        {
            public static int Count() => 1;
        }
        """;

    /// <summary>
    /// Runs every generator over the files, then over each edit in turn with the same driver, as an IDE does keystroke by
    /// keystroke. Returns the output of that driver, that of a cold run over a fresh parse of the files as they end up,
    /// and how many results the edits read anew.
    /// </summary>
    private static (string Carried, string Cold, int Reads) RunAcrossEdits(string[] files, params (int File, string Find, string Replace)[] edits)
    {
        return RunAcrossEdits(files, [], edits);
    }

    /// <summary>
    /// Runs every generator across edits as <see cref="RunAcrossEdits(string[], ValueTuple{int, string, string}[])"/>
    /// does, over files compiled against further references, such as a project an IDE references by its compilation.
    /// </summary>
    private static (string Carried, string Cold, int Reads) RunAcrossEdits(string[] files, MetadataReference[] references, params (int File, string Find, string Replace)[] edits)
    {
        var trees = files.Select(static (text, index) => CSharpSyntaxTree.ParseText(text, GeneratorTestHelper.ParseOptions, path: $"File{index}.cs"));
        Compilation compilation = CSharpCompilation.Create("TestAssembly", trees, [.. GeneratorTestHelper.References, .. references], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = GeneratorTestHelper.CreateFullDriver(GeneratorTestHelper.ParseOptions).RunGenerators(compilation);
        var readsBefore = TransformCache.ReadsOnCurrentThread;

        foreach (var (file, find, replace) in edits)
        {
            var tree = compilation.SyntaxTrees.Single(tree => String.Equals(tree.FilePath, $"File{file}.cs", StringComparison.Ordinal));
            var text = tree.GetText();
            var start = text.ToString().IndexOf(find, StringComparison.Ordinal);
            start.ShouldBeGreaterThanOrEqualTo(0, $"'{find}' isn't in File{file}.cs");

            // An incremental parse, as an IDE makes of each keystroke.
            compilation = compilation.ReplaceSyntaxTree(tree, tree.WithChangedText(text.WithChanges(new TextChange(new TextSpan(start, find.Length), replace))));
            driver = driver.RunGenerators(compilation);
            GeneratorTestHelper.ShouldNotHaveFailed(driver.GetRunResult().Diagnostics);
        }

        var reads = TransformCache.ReadsOnCurrentThread - readsBefore;

        var fresh = CSharpCompilation.Create(
            "TestAssembly",
            compilation.SyntaxTrees.Select(static tree => CSharpSyntaxTree.ParseText(tree.GetText(), GeneratorTestHelper.ParseOptions, tree.FilePath)),
            [.. GeneratorTestHelper.References, .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var cold = GeneratorTestHelper.CreateFullDriver(GeneratorTestHelper.ParseOptions).RunGenerators(fresh).GetRunResult();
        GeneratorTestHelper.ShouldNotHaveFailed(cold.Diagnostics);

        return (Describe(driver.GetRunResult()), Describe(cold), reads);
    }

    /// <summary>
    /// A resolver for references in the shape of the command-line compiler's, whose <c>Equals</c> isn't implemented, so
    /// comparing two compilations' options throws.
    /// </summary>
    private sealed class ThrowingReferenceResolver : MetadataReferenceResolver
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0025:Implement the functionality", Justification = "Throws as the command-line compiler's resolver does.")]
        public override bool Equals(object? other) => throw new NotImplementedException();
        public override int GetHashCode() => 0;
        public override ImmutableArray<PortableExecutableReference> ResolveReference(string reference, string? baseFilePath, MetadataReferenceProperties properties) => [];
    }

    private static string Describe(GeneratorDriverRunResult run)
    {
        var sources = run.Results
            .SelectMany(static result => result.GeneratedSources)
            .OrderBy(static source => source.HintName, StringComparer.Ordinal)
            .Select(static source => $"{source.HintName}\n{source.SourceText}");

        var diagnostics = run.Diagnostics
            .Select(static diagnostic => $"{diagnostic.Id} {diagnostic.Location.SourceTree?.FilePath}{diagnostic.Location.SourceSpan} {diagnostic.GetMessage(CultureInfo.InvariantCulture)}")
            .Order(StringComparer.Ordinal);

        return String.Join("\n", sources.Concat(diagnostics));
    }
    #endregion

    [Test]
    public void SameFilesWithOtherOptions_ShouldNotCompareTheResolversOfTheOptions()
    {
        // Arrange: two builds of one project as a compiler server runs them, each with a driver of its own and options of
        // its own, which hold a resolver whose Equals throws. The same trees keep the first build's results in the cache,
        // so the second build reaches the comparison of the shapes.
        var trees = new[] { English, Dutch }
            .Select(static (text, index) => CSharpSyntaxTree.ParseText(text, GeneratorTestHelper.ParseOptions, path: $"File{index}.cs"))
            .ToArray();

        var first = CSharpCompilation.Create("TestAssembly", trees, GeneratorTestHelper.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithMetadataReferenceResolver(new ThrowingReferenceResolver()));

        var second = CSharpCompilation.Create("TestAssembly", trees, GeneratorTestHelper.References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithMetadataReferenceResolver(new ThrowingReferenceResolver()));

        var expected = Describe(GeneratorTestHelper.CreateFullDriver(GeneratorTestHelper.ParseOptions).RunGenerators(first).GetRunResult());

        // Act
        var run = GeneratorTestHelper.CreateFullDriver(GeneratorTestHelper.ParseOptions).RunGenerators(second).GetRunResult();

        // Assert: no generator failed, and the second build gives what the first gave.
        run.Results.Select(static result => result.Exception).ShouldAllBe(static exception => exception == null);
        Describe(run).ShouldBe(expected);
    }

    [Test]
    public void EditInsideAMethodOfAFileWithoutSets_ShouldReadNothingAnew()
    {
        // Arrange & Act: the keystroke an IDE sees most, which can change no set.
        var (carried, cold, reads) = RunAcrossEdits([English, Dutch, British, Plain], (3, "=> 1;", "=> 2;"), (3, "=> 2;", "=> 3;"));

        // Assert
        carried.ShouldBe(cold);
        reads.ShouldBe(0);
    }

    [Test]
    public void WordingOfASet_ShouldReadThatSetAndTheSetsThatInheritIt()
    {
        // Arrange & Act: the British set inherits the English wording of Cart from another file.
        var (carried, cold, reads) = RunAcrossEdits([English, Dutch, British, Plain], (0, "=> \"Cart\"", "=> \"Trolley\""));

        // Assert: the English set and the British set are read again, and the Dutch one isn't.
        carried.ShouldBe(cold);
        carried.ShouldContain("Trolley");
        reads.ShouldBe(2);
    }

    [Test]
    public void ConstantAWordingReadsInAnotherFile_ShouldBeFollowed()
    {
        // Arrange
        const string brand = """
            namespace TestApp;

            public static class Brand
            {
                public const string Name = "Contoso";
            }
            """;

        var english = English.Replace("=> \"Cart\";", "=> Brand.Name;", StringComparison.Ordinal);

        // Act: a constant's value is a declaration, so every result is read anew.
        var (carried, cold, _) = RunAcrossEdits([english, Dutch, British, brand], (3, "\"Contoso\"", "\"Fabrikam\""));

        // Assert
        carried.ShouldBe(cold);
        carried.ShouldContain("Fabrikam");
    }

    [Test]
    public void DeclarationInAnotherFile_ShouldReadEveryResultAnew()
    {
        // Arrange & Act: an interface of the contract's name, written by hand, changes what the sets list.
        var (carried, cold, reads) = RunAcrossEdits(
            [English, Dutch, British, Plain],
            (3, "public static class Plain", "public interface IShopLocalization { string Cart { get; } }\n\npublic static class Plain"));

        // Assert
        carried.ShouldBe(cold);
        reads.ShouldBeGreaterThanOrEqualTo(3);
    }

    [Test]
    public void DocCommentInAnotherPartOfAPartialSet_ShouldBeFollowed()
    {
        // Arrange: the English set's Cart is declared in a part of its own, in another file.
        var english = English.Replace("public class ShopLocalizationEn", "public partial class ShopLocalizationEn", StringComparison.Ordinal)
            .Replace("    public virtual string Cart => \"Cart\";\n", "", StringComparison.Ordinal)
            .Replace("    public virtual string Cart => \"Cart\";\r\n", "", StringComparison.Ordinal);

        const string part = """
            namespace TestApp;

            public partial class ShopLocalizationEn
            {
                public virtual string Cart => "Cart";
            }
            """;

        // Act: a doc comment is trivia, which no declaration hash holds, in a file the set's part reads.
        var (carried, cold, _) = RunAcrossEdits([english, Dutch, British, part], (3, "    public virtual string Cart", "    /// <summary>The cart.</summary>\n    public virtual string Cart"));

        // Assert
        carried.ShouldBe(cold);
    }

    [Test]
    public void ExcludedMemberOfABaseSetInAnotherFile_ShouldBeFollowed()
    {
        // Arrange & Act: marking a member of the English set as no text changes the contract of every set.
        var (carried, cold, _) = RunAcrossEdits([English, Dutch, British, Plain], (0, "    public virtual string Cart", "    [ExcludeFromLocalizationDiscovery]\n    public virtual string Cart"));

        // Assert
        carried.ShouldBe(cold);
    }

    [Test]
    public void LocalizedMemberEditedInsideAMethodOfItsFile_ShouldReadOnlyThatFileAnew()
    {
        // Arrange: a member marked [Localized] next to a method, and a set in another file.
        const string address = """
            namespace TestApp;

            public sealed class Address
            {
                [CodeChops.Idioma.Localized(en: "City", nl: "Plaats", enGb: "Town")]
                public string City { get; set; } = "";

                public int Count() => 1;
            }
            """;

        // Act
        var (carried, cold, reads) = RunAcrossEdits([English, Dutch, British, address], (3, "=> 1;", "=> 2;"));

        // Assert: the attribute's file changed, so it's read again, and no set is.
        carried.ShouldBe(cold);
        reads.ShouldBe(1);
    }

    [Test]
    public void WordingOfALocalizedMember_ShouldReadOnlyThatAttributeAnew()
    {
        // Arrange
        const string address = """
            namespace TestApp;

            public sealed class Address
            {
                [CodeChops.Idioma.Localized(en: "City", nl: "Plaats", enGb: "Town")]
                public string City { get; set; } = "";
            }
            """;

        // Act: a [Localized] wording is read by its attribute's transform alone, so it declares nothing for the others.
        var (carried, cold, reads) = RunAcrossEdits([English, Dutch, British, address], (3, "en: \"City\"", "en: \"Place\""));

        // Assert
        carried.ShouldBe(cold);
        carried.ShouldContain("\"Place\"");
        reads.ShouldBe(1);
    }

    [Test]
    public void SetDerivingFromSetOfProjectReferencedAsCompilation_ShouldReadNothingAnewOnAnEditInAMethod()
    {
        // Arrange: an IDE references a project of the solution by its compilation. The British set inherits the wording
        // of Cart from a file of that project, which this compilation never holds.
        var library = GeneratorTestHelper.CompileProjectWithGenerators("ShopLibrary", """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace ShopLibrary;

            public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public virtual string Cart => "Cart";
            }

            public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
            {
                public string Cart => "Winkelwagen";
            }
            """);

        const string british = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl", "en-GB")]

            namespace TestApp;

            public sealed class ShopLocalizationEnGb : ShopLibrary.ShopLocalizationEn
            {
            }
            """;

        // Act
        var (carried, cold, reads) = RunAcrossEdits([british, Plain], [library], (1, "=> 1;", "=> 2;"), (1, "=> 2;", "=> 3;"));

        // Assert: the other project's file isn't one to wait for.
        carried.ShouldBe(cold);
        reads.ShouldBe(0);
    }

    [Test]
    public void LocationInAFileTheSetDoesNotDeclare_ShouldFollowThatFile()
    {
        // Arrange: the sets don't declare a text for the enum member GetTextByValue, so LOC300 is reported at that member,
        // in the enum's file.
        const string status = """
            namespace TestApp;

            public enum OrderStatus
            {
                Pending,
                GetTextByValue,
            }
            """;

        const string english = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
            }
            """;

        const string dutch = """
            using CodeChops.Idioma;

            namespace TestApp;

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
            }
            """;

        // Act: a comment moves the member, and changes nothing a file declares.
        var (carried, cold, _) = RunAcrossEdits([status, english, dutch], (0, "public enum OrderStatus", "// The states of an order.\npublic enum OrderStatus"));

        // Assert
        carried.ShouldBe(cold);
        carried.ShouldContain("LOC300 File0.cs");
    }
}
