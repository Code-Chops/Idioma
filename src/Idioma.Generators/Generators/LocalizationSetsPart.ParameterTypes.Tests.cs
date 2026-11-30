using CodeChops.Idioma.Tests.TestHelpers;

namespace CodeChops.Idioma.Tests;

public sealed partial class LocalizationSetsPartTests
{
    [Test]
    public void ParametersOfEveryKindOfType_ShouldBeDeclaredAsTheSetDeclaresThem()
    {
        // Arrange: keywords, types of the set's own namespace, of another, of the global one, and of the framework,
        // with what may be null marked as the set marks it, arrays, tuples with and without names, a delegate, and
        // names that are keywords. The Dutch set declares each as the English one does, so a parameter the contract
        // declared in another way would not compile, or warn about what may be null.
        const string methods = """
            public string Keywords(string? name, int count, decimal price, object? value, nint handle) => "";
            public string OwnNamespace(Size size, Size? optional) => "";
            public string OtherNamespace(Salutation salutation, Order.Line line, Box<Order?>.Lid? lid) => "";
            public string GlobalNamespace(GlobalKind kind) => "";
            public string Framework(DateOnly date, DateTime? time, IReadOnlyList<string?> names, Dictionary<string, List<int>>? counts) => "";
            public string Arrays(string[] names, int[,] grid, string?[]? optional, int[][] jagged, int[]?[] rows) => "";
            public string Tuples((string Name, int Count) pair, (int, string?) unnamed) => "";
            public string Delegates(Func<int, string> format) => "";
            public string @event(string @class, int @int) => "";
            """;

        const string source = $$"""
            #nullable enable
            using System;
            using System.Collections.Generic;
            using CodeChops.Idioma;
            using TestApp.Models;

            [assembly: SupportedLanguages("en", "nl")]

            public enum GlobalKind { One }

            namespace TestApp.Models
            {
                public enum Salutation { Unknown, Madam, Sir }
                public sealed class Order { public sealed class Line; }
                public sealed class Box<T> { public sealed class Lid; }
            }

            namespace TestApp
            {
                public enum Size { Small }

                public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
                {
                    {{methods}}
                }

                public sealed class ShopLocalizationNl : ILocalizationSet, IShopLocalization
                {
                    {{methods}}
                }
            }
            """;

        // Act
        var text = ContractText(Run(source));
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var warnings = GeneratorTestHelper.GetWarningsWithGenerators(source);

        // Assert: a type of another namespace stands by its full name, as a set of another namespace does.
        errors.ShouldBeEmpty();
        warnings.ShouldBeEmpty();
        text.ShouldNotContain("using TestApp.Models;");
        text.ShouldContain("    string Keywords(string? name, int count, decimal price, object? value, nint handle);");
        text.ShouldContain("    string OwnNamespace(Size size, Size? optional);");
        text.ShouldContain("    string OtherNamespace(TestApp.Models.Salutation salutation, TestApp.Models.Order.Line line, TestApp.Models.Box<TestApp.Models.Order?>.Lid? lid);");
        text.ShouldContain("    string GlobalNamespace(GlobalKind kind);");
        text.ShouldContain("    string Framework(System.DateOnly date, System.DateTime? time, System.Collections.Generic.IReadOnlyList<string?> names, System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<int>>? counts);");
        text.ShouldContain("    string Arrays(string[] names, int[,] grid, string?[]? optional, int[][] jagged, int[]?[] rows);");
        text.ShouldContain("    string Tuples((string Name, int Count) pair, (int, string?) unnamed);");
        text.ShouldContain("    string Delegates(System.Func<int, string> format);");
        text.ShouldContain("    string @event(string @class, int @int);");
        text.ShouldContain("public static string @event(string @class, int @int) => GetLocalizationSet<IShopLocalization>()?.@event(@class, @int) ?? ResolveWording<IShopLocalization, ShopLocalizationEn, (string, int)>(\"event\", static (set, values) => set.@event(values.Item1, values.Item2), (@class, @int));");
    }

    [Test]
    public void ParameterTypesOfSetWithoutNullableAnnotations_ShouldCompileWithoutWarnings()
    {
        // Arrange: a set in a file that does not say what may be null. The generated file does, and must not take the
        // set's parameters for ones that are never null.
        const string source = """
            #nullable disable
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string Greeting(string name, string[] titles) => $"Hello, {name}!";
            }

            public sealed class ShopLocalizationNl : ILocalizationSet, IShopLocalization
            {
                public string Greeting(string name, string[] titles) => $"Hallo, {name}!";
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var warnings = GeneratorTestHelper.GetWarningsWithGenerators(source);

        // Assert
        errors.ShouldBeEmpty();
        warnings.ShouldBeEmpty();
    }

    [Test]
    public void NamesStandingBeforeWhatGeneratedMethodWrites_ShouldCompile()
    {
        // Arrange: parameters named like the set and the tuple of values the generated method names itself,
        // like the members of a tuple, like the helpers it calls, and like another text; texts named like those helpers
        // and like the namespace of a parameter's type; and a text with more values than a tuple holds before it nests
        // the rest.
        const string methods = """
            public string Paired(string set, string set_) => set + set_;
            public string Valued(string values, int values_) => values + values_;
            public string Tupled(string Rest, string Item1) => Rest + Item1;
            public string Nine(int a, int b, int c, int d, int e, int f, int g, int h, string i) => $"{a}{b}{c}{d}{e}{f}{g}{h}{i}";
            public string ResolveWording(string GetLocalizationSet, string GetLocalizationSetForValues) => GetLocalizationSet + GetLocalizationSetForValues;
            public string GetLocalizationSetForValues(string ResolveWording) => ResolveWording;
            public string GetLocalizationSet => "Find";
            public string GetKeyedValue(string ResolveKeyedWording) => ResolveKeyedWording;
            public string Name => "Name";
            public string Named(string Name) => Name;
            public string System(DateOnly date) => $"{date}";
            public string CodeChops(string value) => value;
            """;

        const string source = $$"""
            using System;
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace TestApp;

            public sealed class OptionLocalizationEn : ILocalizationSet, IOptionLocalization
            {
                {{methods}}
            }

            public sealed class OptionLocalizationNl : ILocalizationSet, IOptionLocalization
            {
                {{methods}}
            }
            """;

        // Act
        var text = ContractText(Run(source));
        var errors = GeneratorTestHelper.CompileWithGenerators(source);
        var unresolved = GeneratorTestHelper.GetUnresolvedDocReferences(source);

        // Assert
        errors.ShouldBeEmpty();
        unresolved.ShouldBeEmpty();
        text.ShouldContain("static (set__, values) => set__.Paired(values.Item1, values.Item2), (set, set_)");
        text.ShouldContain("static (set, values__) => set.Valued(values__.Item1, values__.Item2), (values, values_)");
        text.ShouldContain(", (int, int, int, int, int, int, int, int, string)>(");
        text.ShouldContain("values.Item8, values.Item9), (a, b, c, d, e, f, g, h, i));");
    }

    [Test]
    [Arguments("using MyApp.Domain;", "", "OrderId")]
    [Arguments("using MyApp.Domain;", "", "OrderId?")]
    [Arguments("using System.Collections.Generic;\nusing MyApp.Domain;", "", "IReadOnlyList<OrderId>")]
    [Arguments("", "using Domain;", "OrderId")]
    [Arguments("using Id = MyApp.Domain.OrderId;", "", "Id")]
    [Arguments("using static MyApp.Domain.Ids;", "", "CustomerId")]
    [Arguments("", "", "MyApp.Domain.OrderId")]
    [Arguments("", "", "LocalId")]
    public void ParameterOfTypeAnotherGeneratorWrites_ShouldCompile(string usingsOfFile, string usingsOfNamespace, string parameterType)
    {
        // Arrange: a type another source generator writes binds to nothing while this one runs, so the contract names
        // it by the words the set writes it in. Those name it only next to the using directives of the set.
        var source = $$"""
            {{usingsOfFile}}
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en", "nl")]

            namespace MyApp.Localization
            {
                {{usingsOfNamespace}}

                public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
                {
                    public string Shipped({{parameterType}} id) => $"Order {id} is on its way";
                }

                public sealed class ShopLocalizationNl : ILocalizationSet, IShopLocalization
                {
                    public string Shipped({{parameterType}} id) => $"Bestelling {id} is onderweg";
                }
            }
            """;

        const string written = """
            namespace MyApp.Domain
            {
                public readonly record struct OrderId(int Value);

                public static partial class Ids
                {
                    public readonly record struct CustomerId(int Value);
                }
            }

            namespace MyApp.Localization
            {
                public readonly record struct LocalId(int Value);
            }
            """;

        // Act
        var errors = GeneratorTestHelper.CompileWithGeneratorsNextToAnother(source, written);

        // Assert
        errors.ShouldBeEmpty();
    }

    [Test]
    public void UsingDirectivesOfSet_ShouldBeRepeatedOnlyForTypeThatBindsToNothing()
    {
        // Arrange: Money binds, so the contract names it by its full name and needs no directive of the set. OrderId is
        // written by another generator. The set imports System as the contract's file does.
        const string source = """
            using System;
            using System.Text;
            using MyApp.Domain;
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace MyApp.Domain
            {
                public readonly record struct Money(decimal Amount);
            }

            namespace MyApp.Localization
            {
                public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
                {
                    public string Total({{type}} value) => $"Total: {value}";
                }
            }
            """;

        // Act
        var bound = ContractText(Run(source.Replace("{{type}}", "Money", StringComparison.Ordinal)));
        var unbound = ContractText(Run(source.Replace("{{type}}", "OrderId", StringComparison.Ordinal)));

        // Assert
        bound.ShouldNotContain("using MyApp.Domain;");
        bound.ShouldNotContain("using System.Text;");
        bound.ShouldContain("string Total(MyApp.Domain.Money value);");
        unbound.ShouldContain("using System.Text;");
        unbound.ShouldContain("using CodeChops.Idioma;");
        unbound.IndexOf("using MyApp.Domain;", StringComparison.Ordinal).ShouldBeInRange(0, unbound.IndexOf("namespace MyApp.Localization;", StringComparison.Ordinal));
        unbound.ShouldContain("string Total(OrderId value);");
        unbound.Split('\n').Count(static line => String.Equals(line.TrimEnd(), "using System;", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Test]
    [Arguments("using global::System;", "using System;")]
    [Arguments("using global::System.Collections.Immutable;", "using System.Collections.Immutable;")]
    [Arguments("using static global::CodeChops.Idioma.Internals.GeneratedCode;", "using static CodeChops.Idioma.Internals.GeneratedCode;")]
    public void UsingDirectiveOfSetWithGlobalAlias_ShouldNotRepeatWhatTheFileImports(string directive, string imported)
    {
        // Arrange: OrderId is written by another generator, so the contract repeats the set's directives. One of them
        // names, after global::, what the contract's file imports itself. Written twice, it would warn (CS0105).
        var source = $$"""
            {{directive}}
            using MyApp.Domain;
            using CodeChops.Idioma;

            [assembly: SupportedLanguages("en")]

            namespace MyApp.Localization;

            public sealed class ShopLocalizationEn : ILocalizationSet, IShopLocalization
            {
                public string Shipped(OrderId id) => $"Order {id} is on its way";
            }
            """;

        // Act
        var text = ContractText(Run(source));
        var errors = GeneratorTestHelper.CompileWithGeneratorsNextToAnother(source, "namespace MyApp.Domain { public readonly record struct OrderId(int Value); }");

        // Assert: once, as the file writes it, next to the directive the type needs.
        errors.ShouldBeEmpty();
        text.ShouldContain("using MyApp.Domain;");
        text.ShouldNotContain(directive);
        text.Split('\n').Count(line => String.Equals(line.TrimEnd(), imported, StringComparison.Ordinal)).ShouldBe(1);
    }
}
