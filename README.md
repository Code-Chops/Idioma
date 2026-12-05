# Idioma

[![NuGet](https://img.shields.io/nuget/vpre/CodeChops.Idioma)](https://www.nuget.org/packages/CodeChops.Idioma)
[![CI](https://github.com/Code-Chops/Idioma/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Code-Chops/Idioma/actions/workflows/ci.yml)
[![Status](https://img.shields.io/badge/status-preview-orange)](https://www.nuget.org/packages/CodeChops.Idioma)

## Why use Idioma?

Fast translations for any .NET 10+ app, written in C# and checked at compile time:

- The build catches the mistakes that resx files hide until a user sees them:
  - A text missing from a language;
  - A translation that never uses a value the original shows;
  - An enum member that has no translation;
  - A key mistyped in `localizer["Checkout"]`, which `IStringLocalizer` looks up only at run time.
- There are no resource files, so you get full IDE support:
  - Autocomplete;
  - Go to definition;
  - Every language's wording on hover;
  - Find all references.
- Translations are C# code instead of fixed strings like resx entries:
  - A translation can pick the right plural for a number ([details](https://github.com/Code-Chops/Idioma#plurals)).
  - The class that holds them can take your app's services in its constructor ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#dependency-injection)).
- Idioma shows texts in less time than IStringLocalizer, and plain texts allocate nothing ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/performance.md)).
- An AI coding assistant translates your texts well:
  - It sees the code that uses them so it knows the context.
  - The build names each missing translation, so the assistant knows when it's done ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/translating.md)).
- The package has no dependencies, and is safe to trim and to publish with Native AOT ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#native-aot)).

### At a glance

Declare your languages once, `[assembly: SupportedLanguages(defaultLanguage: "en", "nl")]`, and write each text in one of three ways:

- **In a set** per language, for texts you reuse, or enum members.
- **Inline**, where you use a text once.
- **As an attribute**, for the label of a type, a property or an enum member.

```csharp
// A set per language
public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
{
    public string Checkout => "Checkout";
}

public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
{
    public string Checkout => "Afrekenen";
}

// An attribute on a type or its member
[Localized(en: "Address", nl: "Adres")]
public class Address
{
    [Localized(en: "City", nl: "Plaats")]
    public string City { get; set; } = "";
}
```

From the English set, the source generator writes the contract `IShopLocalization`, which every set implements, and the class `ShopLocalization`. Each text then shows in the user's language:

```razor
@* A text of a set *@
<button>
  @ShopLocalization.Checkout
</button>

@* A text of a type, written as an attribute *@
<label>
  @(LocalizedText.GetTextOfType<Address>())
</label>
@* A text of its member, written as an attribute *@
<label>
  @(LocalizedText.GetTextByMember<Address>(nameof(Address.City)))
</label>

@* An inline text, written where it shows *@
<button>
  @LocalizedText.Inline(en: "Cancel", nl: "Annuleren")
</button>
```

> Also see the library [Formosa](https://github.com/Code-Chops/Formosa). It generates Blazor forms from your C# models, and writes its texts with Idioma too.

## Getting started

> Each [demo app](https://github.com/Code-Chops/Idioma/blob/main/demos/README.md) is one file that `dotnet run` runs without a project. You can also run them in your browser:
>
> [![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/Code-Chops/Idioma?quickstart=1)

### Install

```shell
dotnet add package CodeChops.Idioma --prerelease
```

Keep `--prerelease` while Idioma is in preview. Without it, the command takes the latest release, which is older than the latest preview.

The package needs .NET 10 or later and C# 14. C# 14 is the default on .NET 10. An older `LangVersion` in your project is build error `LOC104`.

### Declare your languages

Add this to any C# file of your project, after its `using` lines:

```csharp
using CodeChops.Idioma;

[assembly: SupportedLanguages(defaultLanguage: "en", "nl")]
```

From then on, the build checks that every text in the project has all of these languages.

If your texts are in a library, declare your languages in the app's project too. Your users get the app's languages ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/libraries-and-apps.md#the-apps-languages)).

To declare them once for several projects, such as an app and its test project, set the MSBuild property `<SupportedLanguages>en;nl</SupportedLanguages>` in a `Directory.Build.props` instead ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/libraries-and-apps.md#declaring-the-languages-of-many-projects-at-once)).

### Write your texts

Write a text in one of three ways, and mix them as you like.

#### Write a set

A set (like a resx file) is a class that holds related texts in one language. Each text is a property, or a method if it takes a value. Use a set for a text you need in more than one place.

Write the set of your default language as a class whose name ends in the language code in PascalCase, such as `ShopLocalizationEn`. It lists `ILocalizationSet`, and the contract the source generator writes from it:

```csharp
public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
{
    public string Cart => "Cart";
    public string Checkout => "Checkout";
    public string Greeting(string name) => $"Hello, {name}!";
}
```

That makes three names to tell apart:

- `ShopLocalizationEn` is the set you wrote, in your default language.
- `IShopLocalization` is the contract, which lists every text. The source generator writes it from your set.
- `ShopLocalization` is the class you show the texts with. The source generator writes it as well.

Both generated names are the set's name without its language code, and both land in the set's namespace.

For every other language, write a set that lists the same two interfaces:

```csharp
public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
{
    public string Cart => "Winkelwagen";
    public string Checkout => "Afrekenen";
    public string Greeting(string name) => $"Hallo, {name}!";
}
```

The build checks your sets:

- A missing text or a missing language is a build error.
- A set without its contract is a build error too, and your IDE adds the contract.
- A class without `ILocalizationSet` isn't a set, so the build reports its language as missing.

There's nothing to register, because every set is registered automatically.

If you add German to your languages, the build tells you which set to write:

```text
error LOC201: 'ShopLocalization' has no set for 'de', which [assembly: SupportedLanguages] requires.
Add 'class ShopLocalizationDe : ILocalizationSet, IShopLocalization'. A class without ILocalizationSet doesn't count as a set, and neither does a struct, or a nested, generic, or file-local class.
```

An enum gets a set of its own, which lists `IEnumLocalizationSet<TEnum>` ([Enums](#enums)).

#### Write an inline text

An inline text is written where you use it, in markup or in C#. Use one for a text you need in one place only:

```csharp
public string Title => LocalizedText.Inline(en: "Orders", nl: "Bestellingen");
```

`Inline` takes one argument per language you declared, so leaving out a translation doesn't compile. It returns the wording for the user's language, so write the property with `=>`. A property with an initializer keeps the wording of the moment it's set.

To include a value, write it into every language: `LocalizedText.Inline(en: $"Hello, {name}!", nl: $"Hallo, {name}!")`. A Dutch wording that lost its `{name}` is a build error (`LOC402`).

#### Write an attribute

An attribute puts a text on the member it names: a property, a field, an enum member, or a type. It suits a label, such as the name of a property of a model, which a form, a table or an export shows:

```csharp
using CodeChops.Idioma;

[Localized(en: "Address", nl: "Adres")]
public class Address
{
    [Localized(en: "City", nl: "Plaats")]
    public string City { get; set; } = "";

    [Localized(en: "Postal code", nl: "Postcode")]
    public string PostalCode { get; set; } = "";
}
```

`[Localized]` takes one argument per language you declared, as `Inline` does, so leaving out a translation doesn't compile.

Its wording is a constant, so it can't include a value. Write a text with a value in a set or inline.

An inline text and a text written as an attribute are *standalone texts*. Each carries its own wording in every language, and belongs to no set. So an app can't add a language to the standalone texts of a library it uses ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/libraries-and-apps.md#writing-a-library)).

### Show a text

Show a text of a set by its name, wherever you need it:

```razor
<button>
  @ShopLocalization.Checkout
</button>
```

In your IDE, hovering over a text shows its wording in every language, and you can jump to each:

![The popup over ShopLocalization.Checkout in a Razor file shows its wording in English and in Dutch](https://raw.githubusercontent.com/Code-Chops/Idioma/main/docs/images/wording-on-hover.png)

An inline text shows where you write it.

To show a text written as an attribute, ask for it by its type and the name of its member. A type's own text needs only the type ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/attributes.md#finding-a-text-by-its-member)):

```razor
<h2>
  @(LocalizedText.GetTextOfType<Address>())
</h2>

<label>
  @(LocalizedText.GetTextByMember<Address>(nameof(Address.City)))
</label>
```

Each gives a `string`: the wording for the user's language at the moment you read the text. So a text works in markup, in string interpolation, and wherever a `string` is expected, as in `string label = ShopLocalization.Checkout;`. A text written as an attribute is a `string?`, because a member without one gives `null`.

### The user's language

The user's language is `CultureInfo.CurrentUICulture`.
A desktop or console app starts with the language of the user's system ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/desktop-and-console.md)), and a Blazor WebAssembly app with that of the browser.

> An ASP.NET Core app needs request localization, as in `app.UseRequestLocalization([.. LocalizationRegistry.SupportedLanguages])`,
> which sets the language for each request. Without it, every user gets the language of the server. The [ASP.NET Core page](https://github.com/Code-Chops/Idioma/blob/main/docs/aspnet-core.md) has the rest.

Users whose language you don't support see your default language ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#fallback-order)).

An app that keeps the user's language somewhere else, such as in a user profile, makes it `CultureInfo.CurrentUICulture`. An ASP.NET Core app does that for each request ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/aspnet-core.md#a-language-from-the-users-profile)), and a MAUI app when the user picks a language ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/maui.md#switching-languages-in-the-app)).

#### Another language

To get the wording in another language, such as that of an email's recipient, wrap the block that reads the texts in `LocalizationRegistry.UseCurrentCulture`:

```csharp
using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("nl")))
{
    // "Hallo, Anna!", whatever the user's language
    string greeting = ShopLocalization.Greeting("Anna");
}
```

It sets `CultureInfo.CurrentUICulture` and `CultureInfo.CurrentCulture`, so dates, numbers and other libraries' resx strings are Dutch too. The scope follows your code across an `await` ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#another-language)).

### Texts with parameters

A text that takes a value, such as `Greeting` above, is a method. Call it with the value:

```razor
<p>
  @ShopLocalization.Greeting(customer.Name)
</p>
```

Every language implements the method, so each can put the value where it reads best. A set that leaves the method out, or gives it other parameters, doesn't compile. A value can carry a format, as in `$"Total: {amount:N2}"`.

Use the value in every language. A Dutch greeting that lost its `{name}` is a build error:

```text
error LOC402: 'ShopLocalizationNl.Greeting' doesn't use its parameter 'name', but the default wording of 'IShopLocalization.Greeting' shows it. Use 'name' in every language, or users of 'nl' won't see it.
```

A placeholder such as `{0}` gets build warning `LOC403`, because nothing fills it in. Your IDE turns such a text into a method that takes the value.

The values are formatted for `CultureInfo.CurrentCulture`, as in any interpolated string.

### Plurals

A text with parameters can choose its wording by their values, as for a plural:

```csharp
public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
{
    public string ItemsInCart(int count, string shop) => count is 1
        ? $"1 item in your cart at {shop}"
        : $"{count} items in your cart at {shop}";
}

public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
{
    public string ItemsInCart(int count, string shop) => count is 1
        ? $"1 artikel in je winkelwagen bij {shop}"
        : $"{count} artikelen in je winkelwagen bij {shop}";
}
```

Idioma has no plural rules. Each language writes its own conditions in C#: English and Dutch have two forms, and Polish has more ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#texts-with-parameters)).

### Enums

A set of an enum gives every member a text. It lists `IEnumLocalizationSet<TEnum>` in place of `ILocalizationSet`:

```csharp
public enum OrderStatus { Pending, Shipped }

public class OrderStatusLocalizationEn : IEnumLocalizationSet<OrderStatus>, IOrderStatusLocalization
{
    public string Pending => "Pending";
    public string Shipped => "Shipped";
}
```

A member you add to the enum later is a build error in every language until it has a text. A set also works for an enum you can't change, such as `DayOfWeek`. Show a value's text with `order.Status.GetText()`. To keep the wording next to each member instead, mark each one `[Localized]` ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/enums.md#an-attribute-on-each-member)).

## Where Idioma doesn't fit

- When you need to add translations without a new build. Every language is compiled into your assembly, so a new language or a changed wording takes a new build. Where a wording must change without one, your app can ask an `IStringLocalizer` first, such as one that reads a database, and show the text where it has no entry. The key of a text is its name.
- When your translators work in a translation tool, which reads files such as XLIFF.
- When your Blazor WebAssembly app has many languages and many texts. Every user downloads the texts of every language, because each set is code in your assemblies. With resx, a user downloads only the satellite assembly of their own language ([details](https://github.com/Code-Chops/Idioma/blob/main/docs/performance.md#download-size-in-blazor-webassembly)).
- When your app targets .NET 9 or earlier, or can't move to C# 14.

## Documentation

The docs cover the rest, a page per subject:

- [Enums](https://github.com/Code-Chops/Idioma/blob/main/docs/enums.md): a [set of an enum](https://github.com/Code-Chops/Idioma/blob/main/docs/enums.md#a-set-of-the-enum), or [an attribute on each member](https://github.com/Code-Chops/Idioma/blob/main/docs/enums.md#an-attribute-on-each-member).
- [Attributes](https://github.com/Code-Chops/Idioma/blob/main/docs/attributes.md): labels in a form, a table or an export, written with `[Localized]`, and [finding them by their member](https://github.com/Code-Chops/Idioma/blob/main/docs/attributes.md#finding-a-text-by-its-member).
- [Advanced topics](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md): [which wording a user sees](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#fallback-order), [a wording chosen by a value](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#texts-with-parameters) such as a plural or a salutation, [a set in several files](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#a-set-in-several-files), [getting a text by its key](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#getting-a-text-by-its-key), [registering a set by hand](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#registration), and [testing](https://github.com/Code-Chops/Idioma/blob/main/docs/advanced-topics.md#testing).
- [Language codes](https://github.com/Code-Chops/Idioma/blob/main/docs/language-codes.md): how a set's name gives its language, and [regional variants](https://github.com/Code-Chops/Idioma/blob/main/docs/language-codes.md#regional-variants) such as British English.
- [Libraries that use Idioma](https://github.com/Code-Chops/Idioma/blob/main/docs/libraries-and-apps.md): writing a library, and [changing a text of a library](https://github.com/Code-Chops/Idioma/blob/main/docs/libraries-and-apps.md#changing-a-text-of-a-library) in your app.
- [Translating your texts](https://github.com/Code-Chops/Idioma/blob/main/docs/translating.md): with an AI coding assistant, and reviewing each language in a pull request.
- [ASP.NET Core](https://github.com/Code-Chops/Idioma/blob/main/docs/aspnet-core.md): the language of a request, labels and validation messages, and what to watch on a server.
- [Blazor](https://github.com/Code-Chops/Idioma/blob/main/docs/blazor.md): where the sets of a Blazor Web App go, a language picker for every render mode, a browser language the app doesn't have, and dates and numbers.
- [.NET MAUI](https://github.com/Code-Chops/Idioma/blob/main/docs/maui.md): showing a text in XAML, the device's language, and switching languages in the app.
- [Desktop and console apps](https://github.com/Code-Chops/Idioma/blob/main/docs/desktop-and-console.md): WPF, Windows Forms, Avalonia and console apps, texts read once, and switching languages while the app runs.
- [What the build rejects](https://github.com/Code-Chops/Idioma/blob/main/docs/build-errors.md): every build error and warning, by its code.
- [Coming from resx](https://github.com/Code-Chops/Idioma/blob/main/docs/coming-from-resx.md): what becomes what, and [validation and display attributes](https://github.com/Code-Chops/Idioma/blob/main/docs/coming-from-resx.md#validation-and-display-attributes).
- [Performance](https://github.com/Code-Chops/Idioma/blob/main/docs/performance.md): how long a text takes next to `IStringLocalizer`, and what Idioma adds to a download.
- [The demos](https://github.com/Code-Chops/Idioma/blob/main/demos/README.md): four complete apps, each one file that `dotnet run` runs.

## License

MIT. Code the source generator writes into your project is yours, and carries no obligations under this license.
