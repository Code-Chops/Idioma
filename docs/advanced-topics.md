# Advanced topics

The [getting started guide](../README.md#getting-started) covers what most apps need. This page explains what happens behind the texts you write, and covers the tasks the guide leaves out:

- [Fallback order](#fallback-order): which wording a user sees, and [where the user's culture comes from](#the-current-culture)
- [Texts with parameters](#texts-with-parameters): what a call does, a wording chosen by a plural or a salutation, and keeping a public method of a set from becoming a text
- [A set in several files](#a-set-in-several-files): a partial set, such as one with a part next to each component that shows its texts
- [Getting a text by its key](#getting-a-text-by-its-key): for a key your code only has at run time, such as one from a database
- [Registration](#registration): how sets register, and registering a set by hand
- [Reading sets yourself](#reading-sets-yourself): the wording of one set, whatever the user's culture, and every set and language the app registered
- [Native AOT](#native-aot): the languages of an app published without globalization data
- [Testing](#testing): reading a text in a test, and the languages a test project declares

Other subjects have a page of their own, listed in the [README](../README.md#documentation).

## Fallback order

A text is a `string`. Each time you read it, it gives the wording for `CultureInfo.CurrentUICulture`, the first it finds:

1. The wording for that culture, or else for its parent culture. An `en` wording serves `en-US` and `en-GB` alike, and an `en-GB` wording wins over it in Britain. A culture whose name holds its script, as `zh-Hant-TW` does on Apple platforms, tries the name without it right after itself, so a `zh-TW` wording serves it. It skips that name when the app declares it and writes it in another script by default. The build knows that script for the languages written in more than one, such as Chinese and Serbian. So `zh-Hans-TW` skips `zh-TW`, and `sr-Latn-RS` skips `sr-RS`, which is written in Cyrillic. A `no` wording serves `nb-NO` and `nn-NO`, the two written forms of Norwegian, on every platform.
2. The wording for the app's default language, which is the first language it declares. Library texts fall back to it too, so no screen ends up in two languages. A culture that none of the app's languages serves starts here, even when a library has its language. For example, an app declaring `("en", "fr")` shows a Dutch user a library's texts in English, like its own.
3. The wording for the default language of the project that wrote the text.

In an app declaring `("en", "nl", "en-GB")`, whose British set calls the cart "Basket":

| The user's culture | `ShopLocalization.Cart` shows | Because                                            |
|--------------------|-------------------------------|----------------------------------------------------|
| `en-GB`            | Basket                        | It has its own wording                             |
| `en-AU`            | Cart                          | Its parent culture, `en`, has wording              |
| `nl-NL`            | Winkelwagen                   | Its parent culture, `nl`, has wording              |
| `de-DE`            | Cart                          | No app language serves it, so the default language |

### The current culture

A text takes the user's culture from `CultureInfo.CurrentUICulture`, at the moment it's read. An app that keeps the user's culture somewhere else, such as in a session or a user profile, makes it the current UI culture:

- **An ASP.NET Core app** gives the language of the profile to request localization, which sets the culture for each request ([details](aspnet-core.md#a-language-from-the-users-profile)).
- **A MAUI app** sets the culture when the user picks a language ([details](maui.md#switching-languages-in-the-app)).
- **A desktop app**, such as one with WPF, does the same ([details](desktop-and-console.md#switching-languages-while-the-app-runs)).
- **One block of code**, such as the code that writes an email, takes `UseCurrentCulture`, as below.

A [text with parameters](#texts-with-parameters) formats its values for `CultureInfo.CurrentCulture`, as any interpolated string does.

### Another language

A text gives the wording of the moment you read it. To get the wording in another language, such as that of an email's recipient, wrap the block that reads the texts in `LocalizationRegistry.UseCurrentCulture`:

```csharp
using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("nl-NL")))
{
    var order = await orders.FindAsync(id);

    // "Totaal: 1.234,50", whatever the culture of the current user
    string line = $"{ShopLocalization.Total}: {order.Amount:N2}";
}
```

What to know:

- `UseCurrentCulture` sets `CultureInfo.CurrentUICulture`, which chooses the wording, and `CultureInfo.CurrentCulture`, which formats dates and numbers. So the line is Dutch throughout.
- It reaches beyond Idioma. Everything else that reads these cultures follows the scope too, such as another library's resx strings and `ToUpper()`.
- The scope follows your code across an `await`. A task started inside it stays in it until the task ends, also when the scope ends first.
- A scope inside another wins until it's disposed.
- Entering a scope copies the execution context. So wrap a block of texts, not each text.

For the wording of one set, whatever the user's culture, [read the set](#reading-sets-yourself).

## Texts with parameters

A public method of the default-language set that returns a `string` and takes parameters is a text with parameters ([an example](../README.md#texts-with-parameters)). The generated class gets a method with the same name and parameters. The contract repeats the method too, so every language implements it:

```csharp
public static partial class ShopLocalization
{
    public static string ItemsInCart(int count, string shop) => ...;
}

public interface IShopLocalization
{
    string ItemsInCart(int count, string shop);
}
```

Each call of `ShopLocalization.ItemsInCart` hands the values to the method of the set for the user's language, and returns its wording. Nothing is kept. A call allocates only the string the set's method makes. That holds for a user whose language falls back to your default language too, such as a German user of an app in English and Dutch.

A text whose contract lacks a set of one of your languages falls back alone, such as a text of a plugin without Dutch for a Dutch user. Your build doesn't check a plugin's contract (`LOC700`), because it doesn't reference it. In a process that declares no languages, every text falls back alone for a culture without a set of its own ([details](libraries-and-apps.md#the-apps-languages)). Such a text runs the member of its set in the UI culture of the language it falls back to, so a text its wording shows is in that language too. What to know about that switch of the culture:

- It happens on every read of such a text, and costs more than the rest of the text ([details](performance.md#what-the-numbers-mean)).
- The first switch in an execution context copies the context, and the next switches in that context reuse the copy.
- Code that sets an `AsyncLocal`, such as a logging scope or an `Activity`, makes a new execution context. So in an ASP.NET Core request, the copy can come back every few texts.

Write a text without values as a property, because a method without parameters isn't a text. The build rejects such a method in the default-language set (`LOC400`), unless it's an override such as `ToString()` or implements an interface member.

A public method of the default-language set that returns a `string` and takes parameters becomes a text, also when it's a helper. Every language then has to implement it. To keep a helper out:

- Make it `private` or `internal`.
- Make it `static`. A static method is never a text, so it can stay public for other assemblies.
- Mark it `[ExcludeFromLocalizationDiscovery]` where it has to stay public on the instance, such as an override of a public member of a base class. The attribute also keeps a public `string` property from being a text.

The generated class repeats the parameters as the set declares them. So the build rejects a method it can't repeat, such as a generic one or one with a `ref` parameter (`LOC400`). [LOC400](build-errors/LOC4XX-texts-with-parameters.md#loc400) lists every case.

Every language names the parameters as the default-language set does (`LOC401`). The compiler checks their types and order, but not their names. Without this check, a set could swap two parameters of the same type and word each value as the other.

Every language also uses the values the default wording shows (`LOC402`). A Dutch `Greeting(string name) => "Hallo!"` next to an English `$"Hello, {name}!"` is a build error, because Dutch users wouldn't see the name. What counts as showing a value:

- A value the default wording only chooses by, such as `salutation` in a `switch`, doesn't count. So it may go unused in a language that doesn't make that distinction.
- A variable that a pattern declares for the whole value counts as the value. So `count switch { 1 => "1 item", var n => $"{n} items" }` shows `count`.

The contract marks which values the default wording shows. So the check also holds for a set that an app adds to a library's contract. For a contract you wrote by hand, the build reads them from the default-language set in the same assembly.

What else to know:

- **Plurals.** Idioma has no plural rules. Each language chooses its wording for a number in its own set, in C#. `count is 1 ? ... : ...` is right for English and Dutch. A language with more forms writes a condition for each. Polish has three forms for a count:

  ```csharp
  public string ItemsInCart(int count, string shop) => count switch
  {
      1 => $"1 produkt w koszyku w sklepie {shop}",
      _ when count % 10 is >= 2 and <= 4 && count % 100 is not (>= 12 and <= 14) => $"{count} produkty w koszyku w sklepie {shop}",
      _ => $"{count} produktów w koszyku w sklepie {shop}",
  };
  ```

- **Choosing by a value, such as a gender.** A text can take an enum and choose its wording by it, as a plural chooses by a number. Each language writes its own `switch`:

  ```csharp
  public enum Salutation { None, Mr, Ms }

  public class ShopLocalizationEn : ILocalizationSet, IShopLocalization
  {
      public string Welcome(Salutation salutation, string name) => salutation switch
      {
          Salutation.Mr => $"Welcome, Mr {name}",
          Salutation.Ms => $"Welcome, Ms {name}",
          _ => $"Welcome, {name}",
      };
  }

  public class ShopLocalizationNl : ILocalizationSet, IShopLocalization
  {
      public string Welcome(Salutation salutation, string name) => salutation switch
      {
          Salutation.Mr => $"Welkom, meneer {name}",
          Salutation.Ms => $"Welkom, mevrouw {name}",
          _ => $"Welkom, {name}",
      };
  }
  ```

  The English wording only chooses by `salutation`, so a language that doesn't make the distinction may leave it unused (`LOC402`). Every language still shows `name`.

- **Formatting values.** A value in an interpolated string is formatted for `CultureInfo.CurrentCulture`, as anywhere in C#. Inside `UseCurrentCulture`, every value follows the scope.
- **A text as a value.** A text is a `string`, so pass it like any other value: `ShopLocalization.Removed(ShopLocalization.Cart)`. Both are worded at the call, for the same user, so they read in one language.
- **A text inside a wording.** A set can read another text in its wording, as in `$"Press {ShopLocalization.Checkout} to pay"`. That text follows the language of the set. So when a text falls back to English for a Dutch user, the text inside it is English too.
- **Inline texts.** An inline text takes a value as you write it: `LocalizedText.Inline(en: $"Hello, {name}!", nl: $"Hallo, {name}!")`. Every language uses the values that the wording of the default language shows in its interpolated strings (`LOC402`). C# builds the wording of every language before `Inline` picks one. So write a text with a costly value as a method of a set, which builds one wording.
- **Placeholders.** A wording that holds a format-string placeholder, such as `{0}` or `{0:N2}`, gets build warning `LOC403`, in a set and in an inline text. A text shows its wording as written, so nothing would fill the placeholder in. Braces around anything but a number are text. A string passed to a method, such as the format of `string.Format`, gets no warning, because the method may fill the placeholder in. Neither does a text that a validation attribute names as its error message, which it fills in ([details](coming-from-resx.md#validation-and-display-attributes)).

## A set in several files

A set can be a partial class with its parts in several files, such as a part next to each component that shows its texts. Write `ILocalizationSet` and the contract on one part. The other parts hold texts:

```csharp
// ShopLocalizationEn.cs
namespace Shop;

public partial class ShopLocalizationEn : ILocalizationSet, IShopLocalization;
```

```csharp
// Cart/ShopLocalizationEn.Cart.cs
namespace Shop;

public partial class ShopLocalizationEn
{
    public virtual string Cart => "Cart";
    public virtual string Checkout => "Checkout";
}
```

The build reads the parts as one set:

- It discovers the set once, from the part that lists its interfaces.
- The contract lists the texts of every part.
- A text's doc comment is read in the part that declares it.

Every part declares the namespace of the set, also in a folder whose own namespace differs. A part in another namespace is another class, so its texts don't belong to the set.

The sets of other languages can be split differently, or not at all.

A split set keeps one contract. So an app that adds a language to your library, or rewords one of its texts, still writes one set. Several smaller sets would make it write one for each contract.

## Getting a text by its key

`ShopLocalization.GetTextByKey` gives the text with a key. It's for a key your code only has at run time, such as one from a database. Where you know the text, write `ShopLocalization.Checkout`, which the build checks.

```csharp
string? cart = ShopLocalization.GetTextByKey("Cart"); // What ShopLocalization.Cart gives
```

- **The key.** It's the name of the text, in the same letter case.
- **An unknown key.** It gives `null`, such as for a key from a database whose text was renamed since it was stored. Show something else in its place: `ShopLocalization.GetTextByKey(key) ?? key`.
- **Every key.** `ShopLocalization.TextKeys` lists them, sorted by name in ordinal order, as `StringComparer.Ordinal` sorts them. An app can check its stored keys against it at startup.
- **The values.** A text with parameters takes its values after the key, in the order of its parameters: `ShopLocalization.GetTextByKey("ItemsInCart", cart.Count, shop.Name)`. Each value has to be of the type of its parameter, because a value isn't converted. An `int` for a `long` throws `ArgumentException`, and so does a missing value or one too many. So does `null` for a parameter that isn't nullable, such as `string name` in code with nullable reference types. Wrong values throw, where an unknown key doesn't, because they're a mistake in the call and not in the key. So does a key that is `null`.
- **The result.** It's the wording for the user's language, as the text itself gives it.

## Registration

Every set is registered automatically. When an app starts, it registers the sets of every assembly it references, whether it uses that assembly or not. An assembly the app loads later, such as one a Blazor WebAssembly app loads lazily, registers its sets when its code first runs. Loading it alone doesn't. Asking for the text of one of its members with `LocalizedText.GetTextByMember` runs that code too, so a plugin's labels are found before any of its code ran.

A `[ModuleInitializer]` of your own runs before that registration. A text of a set that it reads throws an `InvalidOperationException`, so read the text later, such as in `Main`.

A set whose assembly's code never runs isn't registered, such as the Dutch set in an assembly that a Blazor WebAssembly app loads lazily for Dutch users. Register it yourself once the assembly is loaded, with `LocalizationRegistry.Register<TSet>()`, which creates the set with its parameterless constructor:

```csharp
// After Blazor's LazyAssemblyLoader loaded the assembly with the Dutch set
LocalizationRegistry.Register<ShopLocalizationNl>();
```

It wins over the sets that registered themselves, as every set you register by hand does ([which set wins](libraries-and-apps.md#which-set-wins)).

The source generator discovers every set as the project builds, and writes the code that registers them. That code is a class named after your assembly, `LocalizationRegistrar_MyApp` for `MyApp`, in the namespace `CodeChops.Idioma.Generated`. The class is public in an assembly that has sets or texts written as attributes, so an app that references the assembly can register them at startup. In any other assembly it's internal. It's hidden from autocomplete, but it's still public API. So a library that tracks its public API, such as with Microsoft's public API analyzers, lists the registrar next to the contract and the generated class of every public set.

The texts of members marked `[Localized]` are registered the same way, by the same generated code.

A set is registered by its type, and created when a text of its contract is first shown. So a set whose constructor throws doesn't stop your app from starting, and doesn't stop the texts of other contracts, or standalone texts, which you write inline or as attributes:

- A text that needs the set throws an `InvalidOperationException` that names the set, with the set's own exception inside.
- The next text of that contract creates the set again. So a constructor that failed once, such as on a setting that wasn't loaded yet, doesn't fail its texts for good.

A set that can't be registered automatically gets build error `LOC207`, such as a set without a parameterless constructor. [LOC207](build-errors/LOC2XX-sets.md#loc207) lists every case and its fix. A member marked `[Localized]` whose text can't be registered, such as a member of a private nested type, gets warning [LOC502](build-errors/LOC5XX-inline-texts-and-attributes.md#loc502).

A nested, generic, or file-local class with your own texts isn't discovered, so its language is reported as missing (`LOC201`). Make it a top-level class that isn't generic.

To register a set by hand, such as a set that needs a constructor argument, keep the build from discovering it with `[ExcludeFromLocalizationDiscovery]`. Then call `LocalizationRegistry.Register`:

```csharp
[ExcludeFromLocalizationDiscovery]
public sealed class BrandedShopLocalizationEn(string shopName) : ShopLocalizationEn
{
    public override string Checkout => $"Pay at {shopName}"; // Checkout is virtual in ShopLocalizationEn
}

// At startup:
LocalizationRegistry.Register(new BrandedShopLocalizationEn(configuration["ShopName"]!));
```

For its contract and language, a set you register by hand wins over every set that registered itself. Of several, the one registered last wins ([which set wins](libraries-and-apps.md#which-set-wins)).

The build still counts it as a set of its language, and still requires that language to be listed (`LOC202`).

### Dependency injection

Idioma doesn't register or inject anything itself. A set you register by hand can still take services from your app's container, because you create it yourself:

```csharp
[ExcludeFromLocalizationDiscovery]
public sealed class BrandedShopLocalizationEn(IOptions<ShopOptions> options) : ShopLocalizationEn
{
    public override string Checkout => $"Pay at {options.Value.Name}";
}

// At startup, after builder.Build():
LocalizationRegistry.Register(ActivatorUtilities.CreateInstance<BrandedShopLocalizationEn>(app.Services));
```

What to know:

- **Take only singletons.** The registry keeps one instance of the set for the whole process. So a scoped service, such as a `DbContext`, would be shared by every request.
- **Read a value per request in the text.** Take a singleton such as `IHttpContextAccessor`, and read from it in the text's getter. The set reads it each time a text is shown, so each request gets its own value.
- **Keep the set thread-safe.** Requests read its texts in parallel.
- **Keep a set that registers itself free of what needs disposing.** The registry creates such a set when a text of its contract is first shown. Threads that show its first texts at once may each run its constructor, and the registry keeps the set that's done first. It doesn't dispose the others, nor the one it keeps.

## Reading sets yourself

Besides registering, `LocalizationRegistry` reads a set directly: `LocalizationRegistry.GetLocalizationSet<IShopLocalization>(culture)`.

```csharp
var dutch = CultureInfo.GetCultureInfo("nl");

// The Dutch set itself, whatever the current UI culture
string? checkout = LocalizationRegistry.GetLocalizationSet<IShopLocalization>(dutch)?.Checkout;
```

`GetLocalizationSet` gives the set of the culture, or else of its parent culture, as the `nl` set for `nl-NL`. It doesn't fall back to a default language, as a text does ([fallback order](#fallback-order)). So a culture without a set gives `null`.

For each contract and language, one set wins and words every text, and `GetLocalizationSet` gives that set ([which set wins](libraries-and-apps.md#which-set-wins)). So it's the set a user of the culture sees, where one of the app's languages serves the culture.

A culture that none of the app's languages serves is the exception, because it gets the app's default language. In an app declaring `("en", "fr")`, `GetLocalizationSet` still gives a library's Dutch set, where a Dutch user's texts are English. For the wording a user of any culture sees, read the text inside [`UseCurrentCulture`](#another-language).

Two more members list what's registered, such as for a check at startup or in a test:

- **`LocalizationRegistry.Sets`** gives every set of the app, in the order they apply. For one contract and language, the last one wins. Reading it creates every set that isn't created yet.
- **`LocalizationRegistry.RegisteredLanguages`** gives each language the app has a set for, those of its libraries included. So it can list more languages than `SupportedLanguages`, which are the ones users see.

This lists the languages a set exists for that no user sees, because none of the app's languages serves them:

```csharp
var unseen = LocalizationRegistry.RegisteredLanguages
    .Where(language => !LocalizationRegistry.IsServed(CultureInfo.GetCultureInfo(language)));
```

## Native AOT

Idioma is safe to trim and to publish with Native AOT. It finds no member by reflection, because the source generator writes every lookup as code.

Check one setting of your project. The templates of a Native AOT app, such as `dotnet new console --aot` and `dotnet new webapiaot`, set `<InvariantGlobalization>true</InvariantGlobalization>`. Such an app has no cultures but the invariant one, so every user sees your default language.

Choose one of two settings in the project file ([Microsoft's docs](https://learn.microsoft.com/dotnet/core/runtime-config/globalization)):

- `<InvariantGlobalization>false</InvariantGlobalization>` gives the app every culture, with its dates and numbers.
- `<PredefinedCulturesOnly>false</PredefinedCulturesOnly>`, next to invariant globalization, lets the app create a culture by its name. Texts then follow the user's language, but dates and numbers keep the invariant format, as in `1,234.50`. That suits an app whose texts show no dates or numbers.

## Testing

A test reads a text as your app does, so it gets the wording your sets give:

```csharp
using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("nl-NL")))
{
    Assert.Equal("Afrekenen", ShopLocalization.Checkout);
}
```

What to know:

- **A test project declares its languages.** It's an app, so it needs `[assembly: SupportedLanguages]` ([LOC101](build-errors/LOC1XX-languages.md#loc101)). List the languages your tests read, because the languages of the app it tests don't count in the test process.
- **Choose the culture with `UseCurrentCulture`.** It flows with the test, so tests that run in parallel each keep their own culture. Setting `CultureInfo.CurrentUICulture` works too.
- **A text always reads the sets of the whole app.** A test can't give `ShopLocalization.Checkout` a registry of its own. To read the set a culture gets, use `LocalizationRegistry.GetLocalizationSet<IShopLocalization>(culture)`.
- **`LocalizationRegistry.Register` is for the whole process and has no undo.** A set a test registers stays for every test after it, also those that run in parallel. Register in a fixture that runs once, or keep such tests out of parallel runs.
- **To check one set, create it.** `new ShopLocalizationNl().Checkout` needs no registry and no culture.