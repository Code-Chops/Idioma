using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Tests.TestHelpers;

namespace CodeChops.Idioma.Tests;

public sealed partial class LocalizationSetsPartTests
{
    [Test]
    [Arguments("\"e\", \"nl\"")]
    [Arguments("\"en_US\", \"nl\"")]
    [Arguments("null, \"nl\"")]
    [Arguments("\"e\"")]
    public void InvalidDefaultLanguage_ShouldNotMakeTheNextLanguageTheDefault(string languages)
    {
        // Arrange: the first language is wrong, which LOC102 reports. With the next one as the default, the English set
        // would be reported as unlisted, no contract would be written, and every use of it would stop compiling.
        var source = ShopSets.Replace("\"en\", \"nl\"", languages, StringComparison.Ordinal);

        // Act
        var result = Run(source);
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert: the contract is still written, from the set that starts it, and LOC102 stays the only error.
        DiagnosticIds(result).ShouldBeEmpty();
        ContractText(result).ShouldContain("interface IShopLocalization");
        errors.ShouldHaveSingleItem().Id.ShouldBe(LocalizedTextFactoryGenerator.InvalidLanguagesDiagnosticId);
    }

    [Test]
    [Arguments("\"en\", \"no\"")]
    [Arguments("\"no\", \"en\"")]
    public void SetWhoseNameEndsInItsLanguageTwice_ShouldServeThatLanguage(string languages)
    {
        // Arrange & Act: ConfirmYesNoNo reads as no-NO too, but its contract leaves ConfirmYesNo. It used to be no-NO,
        // so LOC201 asked for the ConfirmYesNoNo it already was, and as the default set it got LOC200.
        var result = Run($$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages({{languages}})]

            namespace TestApp;

            public sealed class ConfirmYesNoEn : ILocalizationSet, IConfirmYesNo
            {
                public string Yes => "Yes";
            }

            public sealed class ConfirmYesNoNo : ILocalizationSet, IConfirmYesNo
            {
                public string Yes => "Ja";
            }
            """);

        // Assert
        DiagnosticIds(result).ShouldBeEmpty();
        ContractText(result).ShouldContain("public interface IConfirmYesNo");
    }

    [Test]
    public void LanguagesFromTheProperty_ShouldBeNamedAsThePropertyInTheMessages()
    {
        // Arrange & Act: the file the SDK writes from <SupportedLanguages>en;nl;de</SupportedLanguages>, next to sets for
        // en, nl and fr.
        var result = GeneratorTestHelper.RunOverFilesWithBuildProperties(LocalizationParts.Sets(), [GeneratorTestHelper.AssemblyInfo("\"en\", \"nl\", \"de\""), """
            using CodeChops.Idioma;

            namespace TestApp;

            public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public virtual string Color => "Color";
            }

            public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
            {
                public string Color => "Kleur";
            }

            public class ShopLocalizationFr : ILocalizationSet, IShopLocalization
            {
                public string Color => "Couleur";
            }
            """], [], (LocalizedTextFactoryGenerator.HasSupportedLanguagesProperty, "true"));

        // Assert: you change the property, so the messages name it, and not the attribute it wrote.
        var diagnostics = result.Results.ShouldHaveSingleItem().Diagnostics;
        diagnostics.Select(static diagnostic => diagnostic.Id).ShouldBe([LocalizationSetsPart.MissingLanguageDiagnosticId, LocalizationSetsPart.UnlistedLanguageDiagnosticId]);
        diagnostics[0].GetMessage().ShouldStartWith("'ShopLocalization' has no set for 'de', which the MSBuild property SupportedLanguages requires.");
        diagnostics[1].GetMessage().ShouldBe("'ShopLocalizationFr' is a set for 'fr', which the MSBuild property SupportedLanguages doesn't list. Add the language to the property, or remove the set.");
    }

    [Test]
    public void SetWhoseContractLeavesAnUnlistedLanguage_ShouldReportLOC202ForThatLanguage()
    {
        // Arrange & Act: ConfirmYesNoDe reads as no-DE too, where no is listed. Its contract leaves ConfirmYesNo, so it's
        // German, as ShopLocalizationDe is. It used to register as no-DE without a word.
        var result = Run("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "no")]

            namespace TestApp;

            public sealed class ConfirmYesNoEn : ILocalizationSet, IConfirmYesNo
            {
                public string Yes => "Yes";
            }

            public sealed class ConfirmYesNoNo : ILocalizationSet, IConfirmYesNo
            {
                public string Yes => "Ja";
            }

            public sealed class ConfirmYesNoDe : ILocalizationSet, IConfirmYesNo
            {
                public string Yes => "Ja";
            }
            """);

        // Assert: no longer code to list, because its name would still give de.
        var diagnostic = SingleDiagnostic(result, LocalizationSetsPart.UnlistedLanguageDiagnosticId);
        diagnostic.GetMessage().ShouldBe("'ConfirmYesNoDe' is a set for 'de', which [assembly: SupportedLanguages] doesn't list. Add the language to the attribute, or remove the set.");
        diagnostic.Properties[LocalizationSetsPart.SuggestedNameProperty].ShouldBe("de");
    }

    [Test]
    public void InvalidDefaultLanguage_ShouldWriteContractOfTwoSetsStartingItOnce()
    {
        // Arrange: without a default language to tell them apart, the Dutch set starts the contract as the English
        // one does. Written twice it would not compile.
        const string source = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("e", "nl")]

            namespace TestApp;

            public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string Checkout => "Checkout";
            }

            public sealed class ShopLocalizationNl : ILocalizationSet, IShopLocalization
            {
                public string Checkout => "Afrekenen";
            }
            """;

        // Act
        var run = Run(source).Results.ShouldHaveSingleItem();
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert
        run.GeneratedSources.Count(generated => generated.HintName.EndsWith(".Localization.g.cs", StringComparison.Ordinal)).ShouldBe(1);
        errors.ShouldHaveSingleItem().Id.ShouldBe("LOC102");
    }

    [Test]
    [Arguments("zh-Hant", "zh-TW", true)]
    [Arguments("zh-Hant", "zh-HK", true)]
    [Arguments("zh-Hant", "zh-MO", true)]
    [Arguments("zh-Hans", "zh-CN", true)]
    [Arguments("zh-Hans", "zh-SG", true)]
    [Arguments("ZH-hans", "zh-cn", true)]
    [Arguments("zh", "zh-TW", true)]
    [Arguments("zh-Hans", "zh-TW", false)]
    [Arguments("zh-Hant", "zh-CN", false)]
    [Arguments("zh-TW", "zh-Hant", false)]
    [Arguments("en", "en-GB", true)]
    [Arguments("en-GB", "en", false)]
    [Arguments("en", "zh-TW", false)]
    public void Language_ShouldServeCulturesThatResolveThroughItAtRunTime(string provided, string requested, bool expected)
    {
        // Arrange & Act: a culture resolves through its parents, which for a Chinese region written without its script
        // is the script (zh-TW under zh-Hant), and no start of its name.
        var serves = SupportedLanguages.Serves(provided, requested);

        // Assert
        serves.ShouldBe(expected);
    }

    [Test]
    public void ChineseRegionDerivedFromSetOfItsScript_ShouldBeAllowed()
    {
        // Arrange & Act: users in Taiwan get the Traditional Chinese wording at run time, so the set derives from a
        // set of its own language, and nothing is left in another one (LOC204).
        var result = Run("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "zh-Hant", "zh-TW")]

            namespace TestApp;

            public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public virtual string Checkout => "Checkout";
            }

            public class ShopLocalizationZhHant : ILocalizationSet, IShopLocalization
            {
                public virtual string Checkout => "結帳";
            }

            public class ShopLocalizationZhTw : ShopLocalizationZhHant;
            """);

        // Assert
        DiagnosticIds(result).ShouldBeEmpty();
    }

    [Test]
    public void LibraryServingChineseRegionThroughItsScript_ShouldReportNothing()
    {
        // Arrange
        var library = GeneratorTestHelper.CompileLibraryWithGenerators("ChineseLibrary", """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "zh-Hans")]

            namespace ChineseLibrary;

            public class GridLocalizationEn : ILocalizationSet, IGridLocalization
            {
                public virtual string First => "First";
            }

            public class GridLocalizationZhHans : ILocalizationSet, IGridLocalization
            {
                public virtual string First => "第一";
            }
            """);

        // Act: users in China get the library's Simplified Chinese set at run time.
        var result = Run("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "zh-CN")]
            """, library);

        // Assert
        DiagnosticIds(result).ShouldBeEmpty();
    }
}
