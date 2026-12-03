using System.Reflection;
using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Internals;
using CodeChops.Idioma.Tests.TestHelpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// Tests for <see cref="PackageNames"/>: the names the build finds this package by, and every build error and warning
/// links to its section of the page that lists them. The tests of each type pin its own name.
/// </summary>
public sealed class PackageNamesTests
{
    #region Fixture
    /// <summary>
    /// A project that references this package, with a contract as the generator writes one.
    /// </summary>
    private static CSharpCompilation Project { get; } = CSharpCompilation.Create(
        "Shop",
        [CSharpSyntaxTree.ParseText("[CodeChops.Idioma.Internals.LocalizationContract] public interface IShopLocalization : CodeChops.Idioma.ILocalizationSet { }", GeneratorTestHelper.ParseOptions)],
        GeneratorTestHelper.References,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static INamedTypeSymbol FindType(string metadataName)
    {
        return Project.GetTypeByMetadataName(metadataName).ShouldNotBeNull(metadataName);
    }
    #endregion

    [Test]
    public void Assembly_ShouldBeTheNameOfThePackageAssembly()
    {
        // Act
        var name = typeof(ILocalizationSet).Assembly.GetName().Name;

        // Assert: the build finds the package among a project's references by this name.
        name.ShouldBe(PackageNames.Assembly);
    }

    [Test]
    public void Namespaces_ShouldBeThoseOfThePackageTypes()
    {
        // Assert: generated code names the package's types in these namespaces.
        typeof(ILocalizationSet).Namespace.ShouldBe(PackageNames.Namespace);
        typeof(GeneratedCode).Namespace.ShouldBe(PackageNames.InternalsNamespace);
    }

    [Test]
    public void TypeChecks_ShouldRecognizeThePackageTypes()
    {
        // Assert: these compare a type part by part, without building its name, so each must hold for the type itself.
        PackageNames.IsLocalizationSet(FindType(PackageNames.LocalizationSet)).ShouldBeTrue();
        PackageNames.IsLocalizationSetOfEnum(FindType($"{PackageNames.EnumLocalizationSet}`1")).ShouldBeTrue();
        PackageNames.IsSupportedLanguagesAttribute(FindType(PackageNames.SupportedLanguagesAttribute)).ShouldBeTrue();
        PackageNames.IsGeneratedContract(FindType("IShopLocalization")).ShouldBeTrue();
        PackageNames.IsContract(FindType("IShopLocalization")).ShouldBeTrue();
    }

    [Test]
    public void HelpLink_ShouldPointAtTheSectionOfTheCode_InTheDocsOfThisRelease()
    {
        // Arrange: the publish workflow tags a release v plus its package version, which the assembly carries.
        var version = typeof(PackageNames).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

        // Act
        var helpLink = PackageNames.HelpLink("LOC201");

        // Assert
        helpLink.ShouldBe($"https://github.com/Code-Chops/Idioma/blob/v{version}/docs/build-errors/LOC2XX-sets.md#loc201");
    }

    [Test]
    public void ReleaseTag_ShouldBeThePackageVersion_WithoutTheCommit()
    {
        // Act
        var tag = PackageNames.ReadReleaseTag();

        // Assert: such as v0.17.0-preview, as Directory.Build.props sets the version of every project.
        tag.ShouldMatch(@"^v\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$");
    }

    [Test]
    public void EveryDiagnostic_ShouldLinkToItsOwnSection()
    {
        // Arrange
        var descriptors = FindDescriptors();

        // Assert: all thirty-five codes, each with one descriptor, so that an IDE lists each code once, with one title.
        var codes = descriptors.Select(static descriptor => descriptor.Id).Distinct(StringComparer.Ordinal).ToArray();
        codes.Length.ShouldBe(35);
        descriptors.Length.ShouldBe(codes.Length);

        foreach (var descriptor in descriptors)
            descriptor.HelpLinkUri.ShouldBe(PackageNames.HelpLink(descriptor.Id), descriptor.Id);
    }

    [Test]
    public void EveryDiagnostic_ShouldHaveTheCategoryOfThePackage()
    {
        // Arrange
        var descriptors = FindDescriptors();

        // Assert: a category of its own. An .editorconfig line that sets the severity of a category of the .NET SDK,
        // such as "Design", would otherwise turn these codes off too.
        foreach (var descriptor in descriptors)
            descriptor.Category.ShouldBe("Idioma", descriptor.Id);
    }

    /// <summary>
    /// Every descriptor the generators and analyzers declare.
    /// </summary>
    private static DiagnosticDescriptor[] FindDescriptors()
    {
        var descriptors = typeof(PackageNames).Assembly.GetTypes()
            .SelectMany(static type => type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            .Where(static field => field.FieldType == typeof(DiagnosticDescriptor))
            .Select(static field => (DiagnosticDescriptor)field.GetValue(null)!)
            .ToArray();

        return descriptors;
    }
}
