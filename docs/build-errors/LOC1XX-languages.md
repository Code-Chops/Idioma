# Build errors about languages

Each code has an example and the fix. The [list of every code](../build-errors.md#all-codes) shows which ones your IDE can fix.

## LOC100

A set lists `ILocalizationSet` next to a contract of its own assembly, but the assembly declares no languages. The generator needs the languages to write the contract. Add `[assembly: SupportedLanguages("en", "nl")]` with your languages, the default first. Or set the MSBuild property `<SupportedLanguages>en;nl</SupportedLanguages>` ([details](../libraries-and-apps.md#declaring-the-languages-of-many-projects-at-once)).

A set that rewords a library's set, or adds a language to a library's contract, needs no languages.

A call of `LocalizedText.Inline` in such an assembly is LOC100 too. The generator writes `Inline` with one parameter per language, so without languages the method doesn't exist, and the compiler reports `CS0117` next to it.

So is a member marked `[Localized]`. The generator writes that attribute with one parameter per language too, so without languages the compiler reports `CS0246` next to it.

The IDE fix declares the languages that an `Inline` call or a `[Localized]` names, in the order it names them. So `LocalizedText.Inline(en: "Orders", nl: "Bestellingen")` adds `[assembly: SupportedLanguages("en", "nl")]` at the top of its file, with English as the default. A call with an argument without a language name gets no fix. Neither does a set, because its name doesn't say which language is the default.

## LOC101

The project builds an app, and it declares no languages. Add `[assembly: SupportedLanguages("en", "nl")]` with your languages, the default first. Or set the MSBuild property `<SupportedLanguages>en;nl</SupportedLanguages>`, which can serve all your apps and test projects at once ([details](../libraries-and-apps.md#declaring-the-languages-of-many-projects-at-once)).

```text
error LOC101: 'Shop.Server' is an app, but it declares no languages. Add [assembly: SupportedLanguages("en", "nl")] with your languages, the default first, or set the MSBuild property <SupportedLanguages>en;nl</SupportedLanguages>.
```

The app's attribute decides the languages your users get, and its first language is the fallback for every text. A library's attribute only describes the library's own texts. So an app declares its languages even when it has no texts of its own:

- a test project
- the server project of a Blazor Web App, which declares the same languages as its client
- an app that keeps its texts in a library

A library needs the attribute only for texts of its own ([LOC100](#loc100)).

The build takes a project for an app when it builds an executable or an Android app. A project that builds as a library but runs as the app, such as an AWS Lambda function, sets the MSBuild property `<IdiomaApplication>true</IdiomaApplication>` in its project file. It then gets LOC101 too ([details](../libraries-and-apps.md#the-apps-languages)).

## LOC102

`[assembly: SupportedLanguages]` lists a language that isn't a culture name, or lists one twice. Both are build errors. List each language once, as a culture name such as `en` or `en-GB`.

A code that has the form of a culture name but names no language, such as `dk` for Danish, is [LOC103](#loc103).

With the MSBuild property `SupportedLanguages`, the message names the property. A quote around a language counts as part of it, so write `<SupportedLanguages>en;nl</SupportedLanguages>`, not `"en";"nl"`.

## LOC103

A language code has the form of a culture name, but its language or its region doesn't exist. This is a warning. The code compiles and its sets are complete, but no user's culture ever matches it:

```csharp
[assembly: SupportedLanguages("en", "dk")] // LOC103: Danish is 'da'
```

```text
warning LOC103: 'dk' won't match any user's culture, because 'dk' isn't an ISO 639-1 language code. Danish is 'da', so write 'da'.
warning LOC103: 'en-UK' won't match any user's culture, because 'UK' isn't an ISO 3166-1 region code. The United Kingdom is 'GB', so write 'en-GB'.
```

Write the code as .NET names the culture. The usual mistake is the code of a country in place of the code of a language:

| Written | Write   | Language or region |
|---------|---------|--------------------|
| `dk`    | `da`    | Danish             |
| `jp`    | `ja`    | Japanese           |
| `cz`    | `cs`    | Czech              |
| `gr`    | `el`    | Greek              |
| `ua`    | `uk`    | Ukrainian          |
| `cn`    | `zh`    | Chinese            |
| `en-UK` | `en-GB` | The United Kingdom |

The build checks two parts of a code:

- A language of two letters is a code of ISO 639-1.
- A region of two letters is a code of ISO 3166-1. `XK` for Kosovo counts too, because .NET uses it.

It doesn't check a longer language such as `fil`, a script such as `Hans`, or a region of three digits such as `419`. A code that doesn't have the form of a culture name is [LOC102](#loc102).

The warning is reported at `[assembly: SupportedLanguages]`, for a language it lists. A set's name gives no region that doesn't exist, because the build reads only real regions from a name. So `ShopLocalizationEnUk` serves `uk`, and [LOC202](LOC2XX-sets.md#loc202) suggests `ShopLocalizationEnGb`.

`se` gets no warning, because it's Northern Sami. Swedish is `sv`.

The build carries its own lists of codes, so it reports the same on every machine. A list can lag behind its standard. If your code is right, turn the warning off with `#pragma warning disable LOC103` around the attribute. With the MSBuild property `SupportedLanguages`, the warning points to no file, so turn it off with `<NoWarn>$(NoWarn);LOC103</NoWarn>` in the project file.

## LOC104

The project declares its languages and compiles with a version of C# older than 14. Remove `<LangVersion>` from the project file, or set it to 14 or later. C# 14 is the default on .NET 10.

```text
error LOC104: Idioma needs C# 14 or later, and this project uses C# 13.0. Remove <LangVersion> from the project file, or set it to 14 or later.
```

The code generated for your languages uses extension members, which C# 14 brings. So the generators write none of it, and the compiler reports what your code then misses, such as the contract of a set (`CS0246`) or `LocalizedText.Inline` (`CS0117`).

A library that declares no languages builds with an older version, such as one that only references a library that uses Idioma. An app always declares its languages ([LOC101](#loc101)), so it needs C# 14.

## LOC105

The MSBuild property `SupportedLanguages` holds languages, but the project doesn't get them. This is a warning. The usual cause is that the project turns off the file the SDK generates with the assembly's version. Remove `<GenerateAssemblyInfo>false</GenerateAssemblyInfo>`, or declare the languages with `[assembly: SupportedLanguages("en", "nl")]` in code.

```text
warning LOC105: The MSBuild property SupportedLanguages declares no languages here, because <GenerateAssemblyInfo> is false. Remove <GenerateAssemblyInfo>false</GenerateAssemblyInfo>, or declare the languages with [assembly: SupportedLanguages("en", "nl")] in code.
```

The package writes `[assembly: SupportedLanguages]` from the property into that file, so without it the property declares nothing. The message names `<GenerateAssemblyInfo>` only when it's false. Otherwise it says that the project compiles no attribute written from the property, as when a target of your own removes the file or the attribute. A project that declares its languages in code gets no warning. A project that needs no languages, such as a library without texts, sets an empty `<SupportedLanguages></SupportedLanguages>` instead ([details](../libraries-and-apps.md#declaring-the-languages-of-many-projects-at-once)).
