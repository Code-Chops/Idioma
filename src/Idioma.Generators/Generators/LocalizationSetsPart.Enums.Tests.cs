using CodeChops.Idioma.Generators;
using CodeChops.Idioma.Tests.TestHelpers;

namespace CodeChops.Idioma.Tests;

public sealed partial class LocalizationSetsPartTests
{
    /// <summary>
    /// An enum with a set per language that holds a text for each of its members.
    /// </summary>
    private const string OrderStatusSets = $$"""
        {{Header}}

        public enum OrderStatus
        {
            Pending,
            Shipped,
        }

        public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
        {
            public string Pending => "Pending";

            /// <summary>
            /// The order is on its way.
            /// </summary>
            public string Shipped => "Shipped";
        }

        public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
        {
            public string Pending => "In behandeling";
            public string Shipped => "Verzonden";
        }
        """;

    [Test]
    public Task SetOfEnum_ShouldEmitTextPerMemberAndMethodThatGivesTextOfValue()
    {
        // Arrange & Act
        var result = Run(OrderStatusSets);

        // Assert
        var run = result.Results.ShouldHaveSingleItem();
        run.Diagnostics.ShouldBeEmpty();

        return Verify(ContractText(result));
    }

    [Test]
    public void SetOfEnum_ShouldCompileWithoutWarningsAndWithResolvedCrefs()
    {
        // Arrange & Act
        var errors = GeneratorTestHelper.CompileWithGenerators(OrderStatusSets);
        var warnings = GeneratorTestHelper.GetWarningsWithGenerators(OrderStatusSets);
        var unresolved = GeneratorTestHelper.GetUnresolvedDocReferences(OrderStatusSets);

        // Assert
        errors.ShouldBeEmpty();
        warnings.ShouldBeEmpty();
        unresolved.ShouldBeEmpty();
    }

    [Test]
    [Arguments("public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization")]
    [Arguments("public sealed class OrderStatusLocalizationNl : ILocalizationSet, IOrderStatusLocalization")]
    public void EnumMemberWithoutText_ShouldNotCompileInAnyLanguage(string dutchSet)
    {
        // Arrange & Act: neither set has a text for Shipped. The contract comes from the enum's members, so it asks
        // both for it, whichever of the two interfaces the Dutch set lists.
        var source = $$"""
            {{Header}}

            public enum OrderStatus { Pending, Shipped }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
            }

            {{dutchSet}}
            {
                public string Pending => "In behandeling";
            }
            """;

        var result = Run(source);
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert: after the texts that are written, and without a word from the generator.
        DiagnosticIds(result).ShouldBeEmpty();
        ContractText(result).ShouldContain("    string Shipped { get; }");
        errors.Select(static error => error.Id).ShouldBe(["CS0535", "CS0535"]);
        errors.ShouldAllBe(static error => error.GetMessage().Contains("IOrderStatusLocalization.Shipped"));
    }

    [Test]
    public void SetOfEnum_ShouldKeepItsTextsInTheOrderTheyAreWrittenAndAddTheRestInTheOrderOfTheEnum()
    {
        // Arrange & Act: a text that is no member, a member, and two members the set has no text for.
        var text = ContractText(Run($$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public enum OrderStatus { Pending, Shipped, Delivered }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Caption => "Order status";
                public string Delivered => "Delivered";
            }
            """));

        // Assert
        string[] members = ["string Caption { get; }", "string Delivered { get; }", "string Pending { get; }", "string Shipped { get; }"];
        members.Select(member => text.IndexOf(member, StringComparison.Ordinal)).ShouldBeInOrder();
        text.ShouldContain("public static string Caption => GetLocalizationSet<IOrderStatusLocalization>()?.Caption");
        text.ShouldContain("public static string Shipped => GetLocalizationSet<IOrderStatusLocalization>()?.Shipped");
    }

    [Test]
    public void EnumMembersOfOneValue_ShouldEachHaveATextAndTheFirstGiveTheTextOfTheValue()
    {
        // Arrange
        var source = $$"""
            {{Header}}

            public enum OrderStatus { Pending, Waiting = Pending, Shipped }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string Waiting => "Waiting";
                public string Shipped => "Shipped";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
                public string Waiting => "Wachtend";
                public string Shipped => "Verzonden";
            }
            """;

        // Act
        var text = ContractText(Run(source));
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert: a switch takes a value once.
        errors.ShouldBeEmpty();
        text.ShouldContain("    string Waiting { get; }");
        text.ShouldContain("        OrderStatus.Pending => OrderStatusLocalization.Pending,");
        text.ShouldNotContain("OrderStatus.Waiting =>");
    }

    [Test]
    public void TextOfDefaultSetThatIsNoMember_ShouldBeReportedNextToTheErrorOfTheSetThatLacksIt()
    {
        // Arrange: Delivered is no member of OrderStatus, and the contract has it, so the Dutch set doesn't compile. A
        // build drops an analyzer's diagnostics next to that error, so the generator reports it.
        const string source = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public enum OrderStatus { Pending }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string Delivered => "Delivered";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var diagnostic = SingleDiagnostic(Run(source), TextOutsideContractAnalyzer.TextOutsideEnumDiagnosticId);

        // Assert: at the text, with the advice the analyzer gives in every other set.
        errors.Select(static error => error.Id).ShouldBe(["CS0535"]);
        diagnostic.Severity.ShouldBe(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        diagnostic.GetMessage().ShouldBe("'OrderStatusLocalizationEn.Delivered' isn't a member of 'OrderStatus', so GetText() never gives it. Add 'Delivered' to 'OrderStatus', move it to a set of its own, or mark it [ExcludeFromLocalizationDiscovery] if it isn't a text.");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.ShouldBe(11);
    }

    [Test]
    public void SetOfEnumOfAnotherNamespaceOrInsideAClass_ShouldCompileWithoutWarningsAndWithResolvedCrefs()
    {
        // Arrange: an enum of another namespace, and an internal enum inside a class, with a member named like a
        // keyword. Texts named like the enum, like the parameter of the generated method, and like what that method
        // calls stand before those names inside the generated class.
        const string source = """
            using CodeChops.Idioma;
            using Domain.Orders;

            [assembly: SupportedLanguages("en")]

            namespace Domain.Orders
            {
                public enum OrderStatus { Pending, Shipped }
            }

            namespace TestApp
            {
                public static class Shipping
                {
                    internal enum Speed { @default, Express }
                }

                public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
                {
                    public string Pending => "Pending";
                    public string Shipped => "Shipped";
            #pragma warning disable LOC305 // Texts that aren't members, kept on purpose
                    public string OrderStatus => "Order status";
                    public string value => "Value";
                    public string ResolveWording => "Unknown";
                    public string TextsByValue => "Texts by value";
                    public string System => "System";
            #pragma warning restore LOC305
                }

                public sealed class SpeedLocalizationEn : IEnumLocalizationSet<Shipping.Speed>, ISpeedLocalization
                {
                    public string @default => "Standard";
                    public string Express => "Express";
                }

                public static class Usage
                {
                    public static string Status => OrderStatusLocalization.GetTextByValue(OrderStatus.Shipped);
                    internal static string Speed => SpeedLocalization.GetTextByValue(Shipping.Speed.@default);
                    public static string StatusOfValue => OrderStatus.Shipped.GetText();
                    internal static string SpeedOfValue => Shipping.Speed.@default.GetText();
                }
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var warnings = GeneratorTestHelper.GetWarningsWithGenerators(source);
        var unresolved = GeneratorTestHelper.GetUnresolvedDocReferences(source);
        var contracts = Run(source).Results.ShouldHaveSingleItem().GeneratedSources.Select(static generated => generated.SourceText.ToString()).ToArray();

        // Assert: the method is as accessible as its enum, and so is the extension method on a value.
        errors.ShouldBeEmpty();
        warnings.ShouldBeEmpty();
        unresolved.ShouldBeEmpty();
        contracts.ShouldContain(static contract => contract.Contains("public static string GetTextByValue(Domain.Orders.OrderStatus value)"));
        contracts.ShouldContain(static contract => contract.Contains("internal static string GetTextByValue(Shipping.Speed value)"));
        contracts.ShouldContain(static contract => contract.Contains("extension(Domain.Orders.OrderStatus value)") && contract.Contains("        public string GetText() =>"));
        contracts.ShouldContain(static contract => contract.Contains("extension(Shipping.Speed value)") && contract.Contains("        internal string GetText() =>"));
    }

    [Test]
    public void PublicSetOfEnumOfAnotherAssembly_ShouldWriteAnInternalGetTextAndAPublicGetTextByValue()
    {
        // Arrange: a public set of DayOfWeek. Two libraries that each export a GetText() on it would make every call
        // that sees both ambiguous (CS0121).
        const string source = """
            using System;
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp
            {
                public sealed class DayLocalizationEn : IEnumLocalizationSet<DayOfWeek>, IDayLocalization
                {
                    public string Sunday => "Sunday";
                    public string Monday => "Monday";
                    public string Tuesday => "Tuesday";
                    public string Wednesday => "Wednesday";
                    public string Thursday => "Thursday";
                    public string Friday => "Friday";
                    public string Saturday => "Saturday";
                }

                public static class Usage
                {
                    public static string Day => DayOfWeek.Monday.GetText();
                }
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var contracts = Run(source).Results.ShouldHaveSingleItem().GeneratedSources.Select(static generated => generated.SourceText.ToString()).ToArray();

        // Assert: the assembly still calls GetText() itself, and other assemblies call GetTextByValue.
        errors.ShouldBeEmpty();
        contracts.ShouldContain(static contract => contract.Contains("public static string GetTextByValue(System.DayOfWeek value)"));
        contracts.ShouldContain(static contract => contract.Contains("extension(System.DayOfWeek value)") && contract.Contains("        internal string GetText() =>"));
    }

    [Test]
    public void MethodNamedAfterEnumMember_ShouldReportLOC400AndLeaveItsTextAProperty()
    {
        // Arrange & Act
        var result = Run($$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public enum OrderStatus { Pending, Shipped }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string Shipped(int parcels) => $"Shipped in {parcels} parcels";
            }
            """);

        // Assert: at the method. The contract still asks for the member's text as a property.
        var diagnostic = SingleDiagnostic(result, LocalizationSetsPart.UnsupportedTextDiagnosticId);
        diagnostic.GetMessage().ShouldContain("'OrderStatusLocalizationEn.Shipped' is a public method that returns a string");
        diagnostic.GetMessage().ShouldContain("it has the name of 'OrderStatus.Shipped', and the text of an enum member is a property, because it takes no values");
        diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan).ShouldBe("Shipped");

        var text = ContractText(result);
        text.ShouldContain("    string Shipped { get; }");
        text.ShouldNotContain("string Shipped(int parcels)");
    }

    [Test]
    public void TextNamedGetTextByValueInSetOfEnum_ShouldReportLOC300AndCompileOtherwise()
    {
        // Arrange & Act: the contract keeps the text, so the sets still compile; only the generated text is left out.
        var errors = GeneratorTestHelper.CompileWithGenerators($$"""
            {{Header}}

            public enum OrderStatus { Pending }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string GetTextByValue => "of";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
                public string GetTextByValue => "van";
            }
            """);

        // Assert
        var error = errors.ShouldHaveSingleItem();
        error.Id.ShouldBe("LOC300");
        error.GetMessage().ShouldBe("'OrderStatusLocalizationEn' has a text named 'GetTextByValue', like the generated method 'OrderStatusLocalization.GetTextByValue', which gives the text of an enum value. The text 'OrderStatusLocalization.GetTextByValue' isn't generated. Rename the text.");
        error.Location.SourceTree!.GetText().ToString(error.Location.SourceSpan).ShouldBe("GetTextByValue");
    }

    [Test]
    public void TextNamedGetTextByValueInSetWithoutEnum_ShouldBeATextLikeAnyOther()
    {
        // Arrange & Act
        var source = $$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string GetTextByValue => "of";
            }
            """;

        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert
        errors.ShouldBeEmpty();
        ContractText(Run(source)).ShouldContain("public static string GetTextByValue => GetLocalizationSet<IShopLocalization>(");
    }

    [Test]
    public void TextNamedGetTextInSetOfEnum_ShouldReportLOC300AndCompileOtherwise()
    {
        // Arrange & Act: the generated class gets an extension method of that name, which is a method of the class.
        var errors = GeneratorTestHelper.CompileWithGenerators($$"""
            {{Header}}

            public enum OrderStatus { Pending }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string GetText => "Get";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
                public string GetText => "Haal op";
            }
            """);

        // Assert
        var error = errors.ShouldHaveSingleItem();
        error.Id.ShouldBe("LOC300");
        error.GetMessage().ShouldBe("'OrderStatusLocalizationEn' has a text named 'GetText', like the generated extension method 'GetText', which gives an enum value its text. The text 'OrderStatusLocalization.GetText' isn't generated. Rename the text.");
        error.Location.SourceTree!.GetText().ToString(error.Location.SourceSpan).ShouldBe("GetText");
    }

    [Test]
    public void EnumMemberWhoseNameIsBeingTyped_ShouldLeaveTheGeneratedFilesWithoutErrors()
    {
        // Arrange: a name not typed yet, which the enum's own file reports (CS1001).
        var source = $$"""
            {{Header}}

            public enum OrderStatus { Pending, , Shipped }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
                public string Shipped => "Shipped";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
                public string Shipped => "Verzonden";
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert: the user's own errors, and none in a generated file, so the error list shows each once.
        errors.ShouldNotBeEmpty();
        errors.Where(static error => error.Location.SourceTree?.FilePath.EndsWith(".g.cs", StringComparison.Ordinal) is true).ShouldBeEmpty();
        ContractText(Run(source)).ShouldContain("string Shipped { get; }");
    }

    [Test]
    public void MemberNamedGetTextByValueOfEnumOfAnotherProject_ShouldReportLOC300AtTheSet()
    {
        // Arrange: an IDE references a project of the solution by its compilation. The enum member then lies in a file of
        // that project, which no diagnostic of this compilation can lie in.
        var library = GeneratorTestHelper.CompileProjectWithGenerators("StatusLibrary", """
            namespace StatusLibrary;

            public enum OrderStatus { Pending, GetTextByValue }
            """);

        // Act
        var diagnostics = GeneratorTestHelper.GetGeneratorDiagnostics($$"""
            {{Header}}

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<StatusLibrary.OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<StatusLibrary.OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "In behandeling";
            }
            """, library);

        // Assert
        var error = diagnostics.Where(static diagnostic => diagnostic.Id is "LOC300").ShouldHaveSingleItem();
        error.Location.SourceTree!.GetText().ToString(error.Location.SourceSpan).ShouldBe("OrderStatusLocalizationEn");
    }

    [Test]
    public void TextNamedGetTextInSetWithoutEnum_ShouldBeATextLikeAnyOther()
    {
        // Arrange & Act
        var source = $$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string GetText => "Get";
            }
            """;

        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert
        errors.ShouldBeEmpty();
        ContractText(Run(source)).ShouldContain("public static string GetText => GetLocalizationSet<IShopLocalization>(");
    }

    [Test]
    [Arguments("TestApp", "IEnumLocalizationSet<OrderStatus>")]
    [Arguments("Domain.Orders", "IEnumLocalizationSet<Domain.Orders.OrderStatus>")]
    public void LanguageWithoutSetOfEnum_ShouldBeToldToAddSetThatListsTheEnum(string enumNamespace, string expectedInterface)
    {
        // Arrange & Act
        var result = Run($$"""
            using CodeChops.Idioma;
            using {{enumNamespace}};

            [assembly: SupportedLanguages("en", "nl")]

            namespace {{enumNamespace}}
            {
                public enum OrderStatus { Pending }
            }

            namespace TestApp
            {
                public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
                {
                    public string Pending => "Pending";
                }
            }
            """);

        // Assert: the set to add lists what the default-language set lists, in the message and in what the IDE writes.
        var diagnostic = SingleDiagnostic(result, LocalizationSetsPart.MissingLanguageDiagnosticId);
        diagnostic.GetMessage().ShouldContain($"Add 'class OrderStatusLocalizationNl : {expectedInterface}, IOrderStatusLocalization'.");
        diagnostic.Properties[LocalizationSetsPart.SuggestedDeclarationProperty].ShouldBe($"public class OrderStatusLocalizationNl : {expectedInterface}, IOrderStatusLocalization");
    }

    [Test]
    public void SetOfEnumInOtherLanguageWithoutContract_ShouldReportLOC205Only()
    {
        // Arrange & Act
        var result = Run($$"""
            {{Header}}

            public enum OrderStatus { Pending }

            public sealed class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
            {
                public string Pending => "Pending";
            }

            public sealed class OrderStatusLocalizationNl : IEnumLocalizationSet<OrderStatus>
            {
                public string Pending => "In behandeling";
            }
            """);

        // Assert: a set like any other, which the generic interface is no contract of.
        var diagnostic = SingleDiagnostic(result, LocalizationSetsPart.MissingContractDiagnosticId);
        diagnostic.GetMessage().ShouldContain("'OrderStatusLocalizationNl' is a set for 'nl' but doesn't implement 'IOrderStatusLocalization'");
        diagnostic.Properties[LocalizationSetsPart.SuggestedNameProperty].ShouldBe("IOrderStatusLocalization");
    }

    [Test]
    public void RegionalSetOfEnum_ShouldDeriveFromSetOfItsLanguageAndOverrideWhatDiffers()
    {
        // Arrange & Act
        var errors = GeneratorTestHelper.CompileWithGenerators("""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "en-GB")]

            namespace TestApp;

            public enum Colour { Grey }

            public class ColourLocalizationEn : IEnumLocalizationSet<Colour>, IColourLocalization
            {
                public virtual string Grey => "Gray";
            }

            public sealed class ColourLocalizationEnGb : ColourLocalizationEn
            {
                public override string Grey => "Grey";
            }
            """);

        // Assert
        errors.ShouldBeEmpty();
    }

    [Test]
    public void SetOfTwoEnums_ShouldGetAMethodForEachAndOneTextForMembersOfOneName()
    {
        // Arrange
        const string source = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public enum Size { Small, Unknown }

            public enum Colour { Red, Unknown }

            public sealed class OptionLocalizationEn : IEnumLocalizationSet<Size>, IEnumLocalizationSet<Colour>, IOptionLocalization
            {
                public string Small => "Small";
                public string Red => "Red";
                public string Unknown => "Unknown";
            }

            public static class Usage
            {
                public static string Size => OptionLocalization.GetTextByValue(TestApp.Size.Unknown);
                public static string Colour => OptionLocalization.GetTextByValue(TestApp.Colour.Unknown);
                public static string SizeOfValue => TestApp.Size.Unknown.GetText();
                public static string ColourOfValue => TestApp.Colour.Unknown.GetText();
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var text = ContractText(Run(source));

        // Assert
        errors.ShouldBeEmpty();
        text.ShouldContain("public static string GetTextByValue(Colour value) => TextsByValue<IOptionLocalization>.TextOf(value);");
        text.ShouldContain("    internal static string TextOf(Colour value) => value switch");
        text.ShouldContain("public static string GetTextByValue(Size value) => TextsByValue<IOptionLocalization>.TextOf(value);");
        text.ShouldContain("    extension(Colour value)");
        text.ShouldContain("    extension(Size value)");
        text.ShouldContain("    internal static string TextOf(Size value) => value switch");
        text.ShouldContain("        Colour.Unknown => OptionLocalization.Unknown,");
        text.ShouldContain("        Size.Unknown => OptionLocalization.Unknown,");
        text.Split("    string Unknown { get; }").Length.ShouldBe(2);
    }

    [Test]
    [Arguments("Get")]
    [Arguments("Find")]
    [Arguments("TextOf")]
    [Arguments("TextOrNullOf")]
    [Arguments("TContract")]
    [Arguments("value")]
    [Arguments("flag")]
    [Arguments("GetTextOfFlags")]
    public void SetOfEnumNamedLikeANameInsideTheSwitchOfItsTexts_ShouldCompile(string enumName)
    {
        // Arrange: an enum named like a method of the class that holds the switch, or like its type parameter, which
        // would hide the enum there (CS0119), and one named like the parameter of a method, which is of the enum's type.
        // Flags, so the switch also gives a combination of flags its texts.
        var source = $$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            [System.Flags]
            public enum {{enumName}} { Pending = 1, Shipped = 2 }

            public sealed class {{enumName}}LocalizationEn : IEnumLocalizationSet<{{enumName}}>, I{{enumName}}Localization
            {
                public string Pending => "Pending";
                public string Shipped => "Shipped";
            }

            public sealed class {{enumName}}LocalizationNl : IEnumLocalizationSet<{{enumName}}>, I{{enumName}}Localization
            {
                public string Pending => "In behandeling";
                public string Shipped => "Verzonden";
            }

            public static class Usage
            {
                public static string Status => {{enumName}}Localization.GetTextByValue(TestApp.{{enumName}}.Shipped);
                public static string StatusOfValue => TestApp.{{enumName}}.Shipped.GetText();
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);

        // Assert
        errors.ShouldBeEmpty();
    }

    [Test]
    [Arguments("Find")]
    [Arguments("TextOrNullOf")]
    public void SetOfEnumOfAnotherAssemblyWithLocalizedMembers_NamedLikeANameInsideTheSwitchOfItsTexts_ShouldCompile(string enumName)
    {
        // Arrange: a library's enum whose members are marked [Localized], so the set also writes the switch that gives
        // null for a value without a text. The set is in the enum's namespace, where the enum stands by its name alone.
        var library = GeneratorTestHelper.CompileLibraryWithGenerators("LibraryWithStatus", $$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace Shop;

            public enum {{enumName}}
            {
                [Localized(en: "Pending", nl: "In behandeling")]
                Pending,

                [Localized(en: "Shipped", nl: "Verzonden")]
                Shipped,
            }
            """);

        var source = $$"""
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace Shop;

            public sealed class {{enumName}}LocalizationEn : IEnumLocalizationSet<{{enumName}}>, I{{enumName}}Localization
            {
                public string Pending => "Pending";
                public string Shipped => "On its way";
            }

            public sealed class {{enumName}}LocalizationNl : IEnumLocalizationSet<{{enumName}}>, I{{enumName}}Localization
            {
                public string Pending => "In behandeling";
                public string Shipped => "Onderweg";
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source, library);
        var text = ContractText(Run(source, library));

        // Assert: both switches name the members.
        errors.ShouldBeEmpty();
        text.Split($"{enumName}.Shipped => {enumName}Localization.Shipped,").Length.ShouldBe(3);
    }

    [Test]
    public void SetOfEnumOfAReferencedAssembly_ShouldHaveATextForEveryMember()
    {
        // Arrange & Act: an enum of the framework, read from metadata.
        var source = """
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace TestApp;

            public sealed class MidpointRoundingLocalizationEn : IEnumLocalizationSet<System.MidpointRounding>, IMidpointRoundingLocalization
            {
                public string ToEven => "To even";
                public string AwayFromZero => "Away from zero";
                public string ToZero => "Toward zero";
                public string ToNegativeInfinity => "Down";
                public string ToPositiveInfinity => "Up";
            }
            """;

        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var text = ContractText(Run(source));

        // Assert
        errors.ShouldBeEmpty();
        text.ShouldContain("public static string GetTextByValue(System.MidpointRounding value) => TextsByValue<IMidpointRoundingLocalization>.TextOf(value);");
        text.ShouldContain("    internal static string TextOf(System.MidpointRounding value) => value switch");
        text.ShouldContain("        System.MidpointRounding.ToEven => MidpointRoundingLocalization.ToEven,");
        text.ShouldContain("        _ => value.ToString(),");
    }
}
