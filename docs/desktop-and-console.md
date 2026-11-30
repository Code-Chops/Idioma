# Desktop and console apps

This page covers a WPF, Windows Forms, Avalonia or console app: the user's language, texts read once, and switching languages while the app runs. A .NET MAUI app has a [page of its own](maui.md).

Other subjects have a page of their own, listed in the [README](../README.md#documentation).

## The user's language

A text follows `CultureInfo.CurrentUICulture`, which such an app takes from the user's system when it starts. So the app only declares its languages, as any app does ([details](libraries-and-apps.md#the-apps-languages)):

```csharp
using CodeChops.Idioma;

[assembly: SupportedLanguages(defaultLanguage: "en", "nl")]
```

A user whose language you don't support sees your default language ([Fallback order](advanced-topics.md#fallback-order)).

To try another language, such as in a console app, wrap the code that reads the texts in `LocalizationRegistry.UseCurrentCulture` ([details](advanced-topics.md#another-language)).

## Texts read once

A text gives the wording of the moment it's read. So what reads a text once keeps the language of that moment:

- `x:Static` in XAML, as in `Content="{x:Static loc:ShopLocalization.Checkout}"`, reads the text when the window is created.
- Code-behind that sets a control's text, such as in the window's constructor.
- A field, or a property with an initializer, as in `string Title { get; } = ShopLocalization.Checkout;`.

That's fine while the language stays the same. To follow a new language, read the texts again.

## Switching languages while the app runs

A language picker in the app does two things:

1. It makes the chosen language the UI culture, which every text follows.
2. It reads the texts again: it creates the window again, or sets each text again. The user loses what a new window doesn't hold, such as what they typed.

For the first, set the UI culture in two places:

```csharp
public static void SelectLanguage(string name)
{
    var culture = CultureInfo.GetCultureInfo(name);

    // For every thread that set no culture itself.
    CultureInfo.DefaultThreadCurrentUICulture = culture;

    // For this thread.
    CultureInfo.CurrentUICulture = culture;
}
```

A culture that an `async` method sets on its thread ends when that method returns. The default is for the whole process, so it lasts for every thread that set no culture itself. Test the switch in the UI framework you ship, because each runs the code of a click in its own way.

Dates and numbers keep their format, because only the UI culture changes. To change their format too, set `CultureInfo.DefaultThreadCurrentCulture` and `CultureInfo.CurrentCulture` as well.
