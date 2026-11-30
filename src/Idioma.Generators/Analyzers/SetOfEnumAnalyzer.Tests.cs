using System.Collections.Immutable;
using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Tests.TestHelpers;
using Microsoft.CodeAnalysis;

namespace CodeChops.Idioma.Tests;

/// <summary>
/// Tests for <see cref="SetOfEnumAnalyzer"/>: every set of the contract of an enum lists
/// <c>IEnumLocalizationSet&lt;TEnum&gt;</c>, in each language.
/// </summary>
public sealed class SetOfEnumAnalyzerTests
{
    #region Fixture
    /// <summary>
    /// A library with a set of a public enum, and one of an internal enum, whose contracts an app's set can implement.
    /// </summary>
    private static MetadataReference StatusLibrary { get; } = GeneratorTestHelper.CompileLibraryWithGenerators("SetOfEnumStatusLibrary", """
        using CodeChops.Idioma;

        [assembly: SupportedLanguages("en", "nl")]

        namespace StatusLibrary;

        public enum OrderStatus { Pending }

        public class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
        {
            public string Pending => "Pending";
        }

        public class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
        {
            public string Pending => "In behandeling";
        }

        internal enum StockStatus { InStock }

        public class StockStatusLocalizationEn : IEnumLocalizationSet<StockStatus>, IStockStatusLocalization
        {
            public string InStock => "In stock";
        }

        public class StockStatusLocalizationNl : IEnumLocalizationSet<StockStatus>, IStockStatusLocalization
        {
            public string InStock => "Op voorraad";
        }

        public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
        {
            public string Cart => "Cart";
        }

        public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
        {
            public string Cart => "Winkelwagen";
        }
        """);

    /// <summary>
    /// A set of the enum <c>OrderStatus</c> in English, and a Dutch set of its contract that lists what
    /// <paramref name="dutchBase"/> holds. The enum <c>PaymentStatus</c> has no texts in the contract.
    /// </summary>
    private static string Sets(string dutchBase) => $$"""
        using CodeChops.Idioma;

        [assembly: SupportedLanguages("en", "nl")]

        namespace TestApp;

        public enum OrderStatus { Pending }
        public enum PaymentStatus { Paid }

        public class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
        {
            public string Pending => "Pending";
        }

        public class OrderStatusLocalizationNl : {{dutchBase}}
        {
            public string Pending => "In behandeling";
        }
        """;

    /// <summary>
    /// A set of two enums in English, and a Dutch set of its contract that lists what <paramref name="dutchBase"/>
    /// holds.
    /// </summary>
    private static string SetsOfTwoEnums(string dutchBase) => $$"""
        using CodeChops.Idioma;

        [assembly: SupportedLanguages("en", "nl")]

        namespace TestApp;

        public enum OrderStatus { Pending }
        public enum PaymentStatus { Paid }

        public class StatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IEnumLocalizationSet<PaymentStatus>, IStatusLocalization
        {
            public string Pending => "Pending";
            public string Paid => "Paid";
        }

        public class StatusLocalizationNl : {{dutchBase}}
        {
            public string Pending => "In behandeling";
            public string Paid => "Betaald";
        }
        """;

    private static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source, params MetadataReference[] references)
    {
        return GeneratorTestHelper.AnalyzeAsync(new SetOfEnumAnalyzer(), source, references);
    }

    private static string At(Diagnostic diagnostic)
    {
        return diagnostic.Location.SourceTree!.ToString()[diagnostic.Location.SourceSpan.Start..];
    }
    #endregion

    [Test]
    [Arguments("ILocalizationSet, IOrderStatusLocalization", "ILocalizationSet, IOrderStatusLocalization")]
    [Arguments("IOrderStatusLocalization, CodeChops.Idioma.ILocalizationSet", "CodeChops.Idioma.ILocalizationSet")]
    public async Task DutchSetListingILocalizationSet_ShouldReportLOC206AtIt(string dutchBase, string at)
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync(Sets(dutchBase));

        // Assert
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("LOC206");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().ShouldBe("'OrderStatusLocalizationNl' doesn't list 'IEnumLocalizationSet<OrderStatus>', which every set of 'IOrderStatusLocalization' lists. List it in place of 'ILocalizationSet'.");
        At(diagnostic).ShouldStartWith(at);
    }

    [Test]
    public async Task DutchSetListingNeitherEnum_ShouldNameBoth()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync(SetsOfTwoEnums("ILocalizationSet, IStatusLocalization"));

        // Assert
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'StatusLocalizationNl' doesn't list 'IEnumLocalizationSet<OrderStatus>' and 'IEnumLocalizationSet<PaymentStatus>', which every set of 'IStatusLocalization' lists. List them in place of 'ILocalizationSet'.");
    }

    [Test]
    public async Task DutchSetListingOneOfTwoEnums_ShouldNameTheOther()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync(SetsOfTwoEnums("IEnumLocalizationSet<OrderStatus>, IStatusLocalization"));

        // Assert: at the set, as it lists no ILocalizationSet to replace.
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.GetMessage().ShouldBe("'StatusLocalizationNl' doesn't list 'IEnumLocalizationSet<PaymentStatus>', which every set of 'IStatusLocalization' lists. List it next to 'IStatusLocalization'.");
        At(diagnostic).ShouldStartWith("StatusLocalizationNl");
    }

    [Test]
    public async Task DutchSetListingEnumOfNoTextsNextToItsOwn_ShouldReportIt()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync(Sets("IEnumLocalizationSet<OrderStatus>, IEnumLocalizationSet<PaymentStatus>, IOrderStatusLocalization"));

        // Assert
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("LOC206");
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().ShouldBe("'OrderStatusLocalizationNl' lists 'IEnumLocalizationSet<PaymentStatus>', but 'IOrderStatusLocalization' has no texts of 'PaymentStatus'. Remove it, or list it in the default-language set too.");
        At(diagnostic).ShouldStartWith("IEnumLocalizationSet<PaymentStatus>");
    }

    [Test]
    public async Task DutchSetListingEnumOfNoTextsInPlaceOfItsOwn_ShouldReportItOnce()
    {
        // Arrange & Act: one mistake, the wrong enum, so one diagnostic.
        var diagnostics = await AnalyzeAsync(Sets("IEnumLocalizationSet<PaymentStatus>, IOrderStatusLocalization"));

        // Assert
        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.GetMessage().ShouldBe("'OrderStatusLocalizationNl' doesn't list 'IEnumLocalizationSet<OrderStatus>', which every set of 'IOrderStatusLocalization' lists. List it in place of 'IEnumLocalizationSet<PaymentStatus>'.");
        At(diagnostic).ShouldStartWith("IEnumLocalizationSet<PaymentStatus>");
    }

    [Test]
    public async Task SetOfContractOfNoEnumListingEnum_ShouldAdviseILocalizationSet()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public enum PaymentStatus { Paid }

            public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string Cart => "Cart";
            }

            public class ShopLocalizationNl : IEnumLocalizationSet<PaymentStatus>, IShopLocalization
            {
                public string Cart => "Winkelwagen";
            }
            """);

        // Assert: without it the class would be no set.
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'ShopLocalizationNl' lists 'IEnumLocalizationSet<PaymentStatus>', but 'IShopLocalization' has no texts of 'PaymentStatus'. Replace it with 'ILocalizationSet', or list it in the default-language set too.");
    }

    [Test]
    public async Task BritishSetListingEnumOfNoTexts_ShouldAdviseToRemoveIt()
    {
        // Arrange & Act: the English set it derives from makes it a set.
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "en-GB")]

            namespace TestApp;

            public enum OrderStatus { Pending }
            public enum PaymentStatus { Paid }

            public class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public virtual string Pending => "Pending";
            }

            public class OrderStatusLocalizationEnGb : OrderStatusLocalizationEn, IEnumLocalizationSet<PaymentStatus>;
            """);

        // Assert
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'OrderStatusLocalizationEnGb' lists 'IEnumLocalizationSet<PaymentStatus>', but 'IOrderStatusLocalization' has no texts of 'PaymentStatus'. Remove it, or list it in the default-language set too.");
    }

    [Test]
    public async Task AppSetOfLibraryEnumListingEnumOfNoTexts_ShouldAdviseToRemoveIt()
    {
        // Arrange & Act: the app can't change the library's default-language set.
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl", "de")]

            namespace TestApp;

            public enum PaymentStatus { Paid }

            public sealed class OrderStatusLocalizationDe : IEnumLocalizationSet<StatusLibrary.OrderStatus>, IEnumLocalizationSet<PaymentStatus>, StatusLibrary.IOrderStatusLocalization
            {
                public string Pending => "In Bearbeitung";
            }
            """, StatusLibrary);

        // Assert
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'OrderStatusLocalizationDe' lists 'IEnumLocalizationSet<PaymentStatus>', but 'IOrderStatusLocalization' has no texts of 'PaymentStatus'. Remove it.");
    }

    [Test]
    public async Task AppSetOfLibraryContractNamingNoEnum_ShouldReportLOC206ForEnumItLists()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl", "de")]

            namespace TestApp;

            public enum PaymentStatus { Paid }

            public sealed class ShopLocalizationDe : IEnumLocalizationSet<PaymentStatus>, StatusLibrary.IShopLocalization
            {
                public string Cart => "Warenkorb";
            }
            """, StatusLibrary);

        // Assert
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'ShopLocalizationDe' lists 'IEnumLocalizationSet<PaymentStatus>', but 'IShopLocalization' has no texts of 'PaymentStatus'. Replace it with 'ILocalizationSet'.");
    }

    [Test]
    public async Task AppSetOfLibraryEnumListingILocalizationSet_ShouldReportLOC206()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl", "de")]

            namespace TestApp;

            public sealed class OrderStatusLocalizationDe : ILocalizationSet, StatusLibrary.IOrderStatusLocalization
            {
                public string Pending => "In Bearbeitung";
            }
            """, StatusLibrary);

        // Assert
        diagnostics.ShouldHaveSingleItem().GetMessage().ShouldBe("'OrderStatusLocalizationDe' doesn't list 'IEnumLocalizationSet<OrderStatus>', which every set of 'IOrderStatusLocalization' lists. List it in place of 'ILocalizationSet'.");
    }

    [Test]
    public async Task AppSetOfLibraryInternalEnum_ShouldReportNothing()
    {
        // Arrange & Act: the app can't name the enum, so it can't list its set interface.
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl", "de")]

            namespace TestApp;

            public sealed class StockStatusLocalizationDe : ILocalizationSet, StatusLibrary.IStockStatusLocalization
            {
                public string InStock => "Auf Lager";
            }
            """, StatusLibrary);

        // Assert
        diagnostics.ShouldBeEmpty();
    }

    [Test]
    [Arguments("IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization")]
    [Arguments("CodeChops.Idioma.IEnumLocalizationSet<TestApp.OrderStatus>, IOrderStatusLocalization")]
    [Arguments("OrderStatusLocalizationEn")] // Derives from the English set, which LOC204 reports
    [Arguments("OrderStatusLocalizationEn, IOrderStatusLocalization")]
    public async Task DutchSetListingOrInheritingSetOfEnum_ShouldReportNothing(string dutchBase)
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync(Sets(dutchBase));

        // Assert
        diagnostics.ShouldBeEmpty();
    }

    [Test]
    public async Task SetsOfContractNotOfAnEnum_ShouldReportNothing()
    {
        // Arrange & Act
        var diagnostics = await AnalyzeAsync("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string Cart => "Cart";
            }

            public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
            {
                public string Cart => "Winkelwagen";
            }
            """);

        // Assert
        diagnostics.ShouldBeEmpty();
    }
}
