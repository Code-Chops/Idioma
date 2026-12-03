using System.Globalization;
using AotSmokeLibrary;
using CodeChops.Idioma;

// The languages come from the MSBuild property SupportedLanguages in the project file.

var failures = new List<string>();

// Only the registrar the source generator writes registers the app's languages, so they show that it ran here.
Expect("languages", String.Join(",", LocalizationRegistry.SupportedLanguages), "en,nl");

using (LocalizationRegistry.UseCurrentCulture(CultureInfo.GetCultureInfo("nl")))
{
    Expect("text of the library for nl", GridLocalization.Title, "Raster");
    Expect("inline text for nl", Orders(), "Bestellingen");
}

if (failures.Count > 0)
{
    foreach (var failure in failures)
        Console.Error.WriteLine(failure);

    return 1;
}

Console.WriteLine("Idioma transitive reference smoke test: OK");
return 0;

void Expect(string what, string? actual, string expected)
{
    if (!String.Equals(actual, expected, StringComparison.Ordinal))
        failures.Add($"{what}: expected \"{expected}\", got \"{actual}\"");
}

// An inline text takes an argument per language only where the generator wrote Inline for this app's languages.
static string Orders()
{
    return LocalizedText.Inline(en: "Orders", nl: "Bestellingen");
}
