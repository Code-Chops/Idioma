# Performance

Idioma shows a text in less time than `IStringLocalizer`, the approach Microsoft recommends for localizing an app. This page compares how long a text takes to show with each, on .NET and in Blazor WebAssembly. It also compares what each adds to a Blazor WebAssembly download.

Other subjects have a page of their own, listed in the [README](../README.md#documentation).

## In short

- A plain text of a set takes less than a tenth of the time `IStringLocalizer` takes on .NET, and about a tenth or less in Blazor WebAssembly. It allocates nothing. A text with a parameter takes about a tenth on .NET and an eighth in Blazor WebAssembly, and allocates only the string it returns.
- A user whose language falls back takes as long as any other, such as a German user of an app in English and Dutch.
- A plain inline text takes about a tenth of the time or less. A text written as an attribute takes about a seventh or less on .NET, and a fifth or less in Blazor WebAssembly.
- Idioma adds more to a download. For 100 texts, it adds 26.9 KB and 1.8 KB for each extra language. resx and `IStringLocalizer` add 19.3 KB, and 3.9 KB for a user whose language isn't the default. With AOT, Idioma also adds 215 KB of native code before compression, and resx 76 KB.

So speed rarely decides between them. A page that shows 200 texts spends about 9 µs on them with `IStringLocalizer` on .NET, and under 1 µs with Idioma's sets. With Mono's interpreter, that's about 0.15 ms, and under 0.01 ms. With AOT, it's about 0.04 ms, and 3 µs.

## What was measured

Three texts: `Checkout` (plain), `Cart` (British English rewords it as "Basket"), and `Greeting(name)` (with a parameter). Four approaches show them:

- **IStringLocalizer**: `localizer["Checkout"]` on an `IStringLocalizer<Shop>`, from resx files and the class resx generates for them.
- **Idioma set**: `ShopLocalization.Checkout`.
- **Inline**: `LocalizedText.Inline(...)`, called each time the text is shown, as markup calls it on every render.
- **Attribute**: `LocalizedText.GetTextByMember<ShopLabels>(nameof(ShopLabels.Checkout))` for a property marked `[Localized]`, as a form finds the label of a field. An attribute takes no value, so it has no text with a parameter.

The app declares `("en", "nl", "en-GB")`. "Region" is a British user. "Fallback" is a German user, who sees English, the default language.

Each benchmark first checks that every approach shows the expected wording, so none is timed doing less work.

The numbers come from one run on an AMD Ryzen AI 9 HX PRO 370 on Windows 11, with .NET 11.0.0, BenchmarkDotNet 0.16.0-preview.2 and a headless Chrome 158. [Its tables](../benchmarks/results) are kept. Compare the factors rather than the nanoseconds, because those depend on the machine and on how busy it is. On .NET, each benchmark ran in three processes, because its time varies more from one process to the next than within one.

## Showing a text

Each benchmark shows one text once, as a render does. The `IStringLocalizer` column shows how long that takes. The other columns show their time as a factor of it, so 0.50× takes half as long. On .NET, a cell also shows the bytes allocated.

### On .NET

| Text, user's culture                  | IStringLocalizer | Idioma set   | Inline       | Attribute  |
|---------------------------------------|------------------|--------------|--------------|------------|
| Plain text, default language          | 45 ns, 72 B      | 0.07×, 0 B   | 0.10×, 0 B   | 0.15×, 0 B |
| Plain text, second language           | 46 ns, 72 B      | 0.06×, 0 B   | 0.10×, 0 B   | 0.14×, 0 B |
| Plain text, region                    | 143 ns, 168 B    | 0.02×, 0 B   | 0.03×, 0 B   | 0.05×, 0 B |
| Reworded text, region                 | 44 ns, 72 B      | 0.07×, 0 B   | 0.10×, 0 B   | 0.15×, 0 B |
| Plain text, fallback                  | 46 ns, 72 B      | 0.06×, 0 B   | 0.10×, 0 B   | 0.14×, 0 B |
| Text with parameter, default language | 70 ns, 152 B     | 0.09×, 48 B  | 0.24×, 144 B | –          |
| Text with parameter, second language  | 68 ns, 152 B     | 0.09×, 48 B  | 0.24×, 144 B | –          |
| Text with parameter, region           | 163 ns, 248 B    | 0.04×, 48 B  | 0.12×, 144 B | –          |
| Text with parameter, fallback         | 67 ns, 152 B     | 0.09×, 48 B  | 0.24×, 144 B | –          |

### In Blazor WebAssembly

Blazor WebAssembly runs .NET code on Mono's interpreter by default. With AOT (`RunAOTCompilation`), the publish compiles that code to WebAssembly. Each approach then runs two to four times as fast, and the [download](#download-size-with-aot) grows. Both were measured.

The browser has no BenchmarkDotNet, so the app times each text itself. Each time is the median of nine rounds of at least 25 ms, after a warm-up, without the cost of the loop. The first page load is dropped, because Chrome hadn't optimized the WebAssembly yet.

With Mono's interpreter:

| Text, user's culture                  | IStringLocalizer | Idioma set | Inline | Attribute |
|---------------------------------------|------------------|------------|--------|-----------|
| Plain text, default language          | 711 ns           | 0.06×      | 0.08×  | 0.15×     |
| Plain text, second language           | 736 ns           | 0.06×      | 0.08×  | 0.13×     |
| Plain text, region                    | 2,297 ns         | 0.04×      | 0.03×  | 0.04×     |
| Reworded text, region                 | 700 ns           | 0.06×      | 0.08×  | 0.14×     |
| Plain text, fallback                  | 733 ns           | 0.05×      | 0.08×  | 0.14×     |
| Text with parameter, default language | 1,179 ns         | 0.12×      | 0.28×  | –         |
| Text with parameter, second language  | 1,173 ns         | 0.12×      | 0.28×  | –         |
| Text with parameter, region           | 2,672 ns         | 0.05×      | 0.12×  | –         |
| Text with parameter, fallback         | 1,177 ns         | 0.13×      | 0.31×  | –         |

With AOT:

| Text, user's culture                  | IStringLocalizer | Idioma set | Inline | Attribute |
|---------------------------------------|------------------|------------|--------|-----------|
| Plain text, default language          | 217 ns           | 0.07×      | 0.08×  | 0.13×     |
| Plain text, second language           | 187 ns           | 0.08×      | 0.10×  | 0.14×     |
| Plain text, region                    | 524 ns           | 0.03×      | 0.04×  | 0.06×     |
| Reworded text, region                 | 186 ns           | 0.09×      | 0.10×  | 0.15×     |
| Plain text, fallback                  | 192 ns           | 0.08×      | 0.10×  | 0.15×     |
| Text with parameter, default language | 313 ns           | 0.13×      | 0.30×  | –         |
| Text with parameter, second language  | 316 ns           | 0.13×      | 0.29×  | –         |
| Text with parameter, region           | 665 ns           | 0.06×      | 0.14×  | –         |
| Text with parameter, fallback         | 331 ns           | 0.13×      | 0.28×  | –         |

The times in the browser vary more between runs than those on .NET, most of all on a machine that is busy with other work. Compare the factors rather than the nanoseconds. One cell can still be off, such as a British user's plain text of a set with the interpreter: 88 ns in this run, and about 40 ns for the other users.

### What the numbers mean

- **Plain text.** Idioma keeps, per culture, the set that words each text. So showing a text reads that table and calls the set's property, which allocates nothing.
- **Region.** A British user's text costs a set the same as any other, because Idioma works out once which set words it. `IStringLocalizer` looks for British wording first on every call. So a text that comes from English takes it three times as long, about 143 ns and 168 bytes on .NET.
- **Text with parameter.** Idioma hands the values to the method of the set for the user's language. That takes about 6 ns on .NET, and allocates only the string the method makes, 48 bytes here.
- **Fallback.** A German user sees English, the default language, as fast as an English user does, also for a text with a parameter. Every text the English wording shows falls back to English too, so its method runs without a switch of the thread's culture.
- **Inline.** A plain inline text picks one of the wordings it's called with. That takes about 4.7 ns on .NET, and allocates nothing.
- **Inline text with parameter.** C# builds the wording of every language before `Inline` picks one. With three languages, that takes about 16 ns and allocates 144 bytes, and it grows with each language. For a text you show often, write a method of a set, which builds one wording.
- **Attribute.** Idioma finds the text by its type and the name of its member on each call. It compares the name as an object first, and `nameof(Address.City)` gives the same string every time. That takes about 6.6 ns on .NET, and allocates nothing.

A text switches the thread's UI culture only where it falls back alone. That's for a culture the app shows whose contract lacks its set, such as a plugin's contract without Dutch for a Dutch user. It's also for every culture without a set of its own, in a process that declares no languages. These cases aren't in the tables. What to know about them:

- Such a text switches the culture and back on every read, which costs more than the rest of the text.
- The first switch in an execution context copies the context, and the next switches in that context reuse the copy.
- Code that sets an `AsyncLocal`, such as a logging scope or an `Activity`, makes a new execution context. So in an ASP.NET Core request, the copy can come back every few texts.

## Labels and enum values

Idioma can also find a label by its `PropertyInfo`, and give the text of a type or of a value of an enum. Here it's compared with .NET's `[Display]` attribute, which reads its wording from the same resource file. .NET reads an attribute through reflection, so a framework that shows forms reads `[Display]` once and keeps it. Both ways are measured.

Each row finds one label and shows it once, for a Dutch user, on .NET:

| Approach           | What's measured                                        | Time    | Allocated |
|--------------------|--------------------------------------------------------|---------|-----------|
| .NET's `[Display]` | Its attribute read once and kept                       | 35 ns   | 0 B       |
| .NET's `[Display]` | Its attribute read from the property each time         | 793 ns  | 760 B     |
| Idioma             | `GetTextByMember<Order>(nameof(Order.Checkout))`       | 6.5 ns  | 0 B       |
| Idioma             | `GetTextByMember(property)`, by a `PropertyInfo`       | 9.8 ns  | 0 B       |
| Idioma             | `GetTextOfType<Order>()`                               | 5.2 ns  | 0 B       |
| Idioma             | `status.GetText()`, an enum with `[Localized]` members | 4.9 ns  | 0 B       |
| Idioma             | `status.GetText()`, a set of the enum                  | 3.1 ns  | 0 B       |

- **`[Display]`.** With its attribute kept, a label takes 35 ns, most of it the lookup in the resource file. Read each time, it takes about 0.8 µs and allocates 760 bytes, because .NET creates the attribute anew on every read.
- **Idioma.** A label takes 3 to 10 ns, less than a third of what a kept `[Display]` takes. It allocates nothing, and the caller has nothing to keep. An enum's `GetText()` first asks whether a set of another assembly gives the enum its texts, and else chooses the text in a `switch`.

These rows weren't measured in Blazor WebAssembly.

## Download size in Blazor WebAssembly

Each size is what an approach adds to the same app without localization, which shows the 100 texts as English strings. It's with Mono's interpreter, compressed with Brotli as a server sends it. [AOT](#download-size-with-aot) adds more, because it also compiles code into `dotnet.native.wasm`.

| What's downloaded                      | resx and `IStringLocalizer` |                 Idioma |
|----------------------------------------|----------------------------:|-----------------------:|
| Its own assemblies                     |                     11.3 KB |                13.8 KB |
| Its texts and their generated code     |                      4.0 KB |                 9.0 KB |
| What it keeps of .NET's own assemblies |                      3.9 KB |                 4.0 KB |
| The rest, such as `dotnet.js`          |                      0.1 KB |                 0.1 KB |
| **100 texts in the default language**  |                 **19.3 KB** |            **26.9 KB** |
| Each extra language                    |  3.9 KB, only for its users | 1.8 KB, for every user |

- A user of resx downloads only the satellite assembly of their own language. Every user of Idioma downloads the set of every language. So in an app in English and Dutch, a Dutch user downloads 23.2 KB with resx and 28.7 KB with Idioma.
- A set in an assembly of its own, which the app loads lazily, doesn't pay off for 100 texts. An English user then downloads 44.0 KB, and a Dutch user 49.1 KB.
- Most of what Idioma keeps of .NET is `System.Threading` (1.7 KB), `System.Collections.Immutable` (1.3 KB) and `System.Private.CoreLib` (0.8 KB). An app that uses them itself downloads them anyway.

### Download size with AOT

With AOT, the publish also compiles the code of each assembly into `dotnet.native.wasm`, which every user downloads. So the table also gives what an approach adds to that file, before compression.

| What's downloaded                      | resx and `IStringLocalizer` |                 Idioma |
|----------------------------------------|----------------------------:|-----------------------:|
| Its own assemblies                     |                     10.4 KB |                12.0 KB |
| Its texts and their generated code     |                      3.7 KB |                 6.4 KB |
| What it keeps of .NET's own assemblies |                      1.1 KB |                 0.7 KB |
| The rest, such as `dotnet.js`          |                      0.1 KB |                 0.1 KB |
| **100 texts in the default language**  |                 **15.4 KB** |            **19.3 KB** |
| Each extra language                    |  3.9 KB, only for its users | 1.7 KB, for every user |
| Native code, before compression        |                     76.1 KB |               215.2 KB |
| Native code for each extra language    |                      0.0 KB |                 8.5 KB |

- An extra language adds native code for Idioma alone, because a set is a class. A satellite assembly of resx holds only data.
- Compressed, the native code took about 38 KB for Idioma and 11 KB for resx in this run. Those numbers move by kilobytes from one publish to the next, because Brotli's result for a file of several megabytes moves that much when a little of it changes.
- A set loaded lazily pays off even less with AOT. With the Dutch set in an assembly of its own, `dotnet.native.wasm` grows by 479.9 KB before compression, instead of 223.7 KB, and every user downloads it.

## Run it yourself

The benchmarks are in [`benchmarks`](../benchmarks). One script runs them all in about 12 minutes, and writes the tables to `benchmarks/results`:

```shell
./benchmarks/run.sh
```

- It needs Chrome. Set `CHROME` to its path when it's installed somewhere else.
- The AOT steps need the `wasm-tools` workload: `dotnet workload install wasm-tools`. Without it, the script skips those steps. It keeps the AOT table of an earlier run, and writes the download sizes without AOT.

To compare two versions of your code, run only the .NET benchmarks you need, with `--quick`. That's one process per benchmark, with fewer iterations, so each takes a few seconds:

```shell
dotnet run -c Release --project benchmarks/Idioma.Benchmarks -- --quick --filter '*IdiomaSet*'
```

Its numbers vary more than those of a full run, so the tables in `benchmarks/results` come from the script.
