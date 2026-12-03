# Build errors about libraries

Each code has an example and the fix. The [list of every code](../build-errors.md#all-codes) shows which ones your IDE can fix.

## LOC700

A library you reference has no set for one of your languages. The message names the set to add to your app:

```text
error LOC700: No set serves 'Shop.IShopLocalization' in 'de', which this assembly supports. Add 'class ShopLocalizationDe : ILocalizationSet, Shop.IShopLocalization'.
```

The IDE fix adds that class in a file of its own, without texts, as the fix of [LOC201](LOC2XX-sets.md#loc201) does. The file goes next to the one that lists your languages, and the class gets that file's namespace. With the MSBuild property `SupportedLanguages`, the file goes in the project's folder, and the class gets the project's default namespace. It names the contract after a `using` of its namespace, as in `using Shop;` and `IShopLocalization`, and writes its full name only where the short one would mean another type. The enum of a set of an enum, in `IEnumLocalizationSet<OrderStatus>`, is named the same way. "Fix all" adds a set for every library and language at once.

See [a language the library lacks](../libraries-and-apps.md#a-language-the-library-lacks).

## LOC701

A library you reference has standalone texts that lack one of your languages. A standalone text is one the library writes with `LocalizedText.Inline` or `[Localized]`, which carries its wording itself. This is a warning. Nothing outside the library can add a language to them, so your users see those texts in your app's default language. Where the library lacks that language too, they see the library's default language. The message names the language they see:

```text
warning LOC701: 'Shop' has standalone texts without 'de', which this assembly supports. No set added here can translate them, so users of 'de' will see them in 'en'.
```

The texts on the members of a library's enum count too, even where your app gives that enum its languages with a set of the enum ([Enums](../enums.md#a-set-of-the-enum)). The library's build marks only that it has standalone texts, not which, so the warning can't tell they're covered.

To accept it, add `LOC701` to `<NoWarn>` in the project file, or put `#pragma warning disable LOC701` around `[assembly: SupportedLanguages]`, where it's reported. With the MSBuild property `SupportedLanguages`, the warning points to no file, so only `<NoWarn>` turns it off.

## LOC702

A library you reference was built with a version of Idioma that your version may not run. Your app runs every library with the one version of the package it references. A new major version may change what a library built with an earlier one calls: the code the generator wrote into it, and Idioma's own API. So such a library could fail when your app starts, before `Main`:

```text
error LOC702: 'Shop' was built with CodeChops.Idioma 0.14, and this project uses 0.15. Code built with 0.14 may not run with 0.15, so update 'Shop' to a version built with 0.15, or rebuild it.
```

Below 1.0, a new minor version may break a library too, as semantic versioning lets anything change there. A library built with a newer version than yours may call what your version doesn't have yet. So these are reported:

- another major version, such as 1.x next to 2.x
- below 1.0, another minor version, such as 0.14 next to 0.15
- from 1.0, a library built with a newer minor version than yours, such as a library built with 1.9 in an app on 1.2

A patch, such as 0.15.0 next to 0.15.2, isn't reported. Neither is a library built with an older minor version from 1.0 on, such as one built with 1.2 in an app on 1.9.

For a library built with an older version, update the library to a version built with your version of Idioma, or one it runs. If the library is yours, build it again with your version. For a library built with a newer version, update Idioma in your project to that version or later.
