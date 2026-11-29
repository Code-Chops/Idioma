Download sizes, with the interpreter, compressed with Brotli as a server sends them. Each approach is measured against the same app without localization, which shows the 100 texts as English strings:

| What's downloaded | resx and IStringLocalizer | Idioma |
|---|---:|---:|
| The approach, with 100 texts in the default language | 17.8 KB | 26.3 KB |
| Of that, its own assemblies | 11.3 KB | 13.9 KB |
| Of that, the app's assembly | 4.0 KB | 9.0 KB |
| Of that, .NET's own assemblies | 2.5 KB | 3.4 KB |
| Of that, the rest, such as dotnet.js | 0.1 KB | 0.1 KB |
| Each extra language of 100 texts | 3.7 KB | 1.7 KB |

The files that grow by 0.5 KB or more, with 100 texts in the default language:

| File | resx and IStringLocalizer | Idioma |
|---|---:|---:|
| CodeChops.Idioma.wasm | 0.0 KB | 13.9 KB |
| Idioma.Benchmarks.Size.wasm | 4.0 KB | 9.0 KB |
| Microsoft.Extensions.Localization.Abstractions.wasm | 2.5 KB | 0.0 KB |
| Microsoft.Extensions.Localization.wasm | 8.8 KB | 0.0 KB |
| System.Collections.Immutable.wasm | 0.1 KB | 1.3 KB |
| System.Private.CoreLib.wasm | 1.2 KB | 0.1 KB |
| System.Threading.wasm | 0.0 KB | 1.7 KB |

Idioma in two languages, with the Dutch set in an assembly of its own that the app loads lazily, so only a Dutch user downloads it. Measured against the same app without localization:

| What's downloaded | Both sets in the app's assembly | The Dutch set loaded lazily |
|---|---:|---:|
| By a user of the default language | 28.0 KB | 44.7 KB |
| By a Dutch user | 28.0 KB | 49.7 KB |
| Of that, the Dutch set | 1.7 KB | 5.1 KB |

Download sizes, with AOT, compressed with Brotli as a server sends them. Each approach is measured against the same app without localization, which shows the 100 texts as English strings:

| What's downloaded | resx and IStringLocalizer | Idioma |
|---|---:|---:|
| The approach, with 100 texts in the default language | 15.4 KB | 19.3 KB |
| Of that, its own assemblies | 10.4 KB | 12.0 KB |
| Of that, the app's assembly | 3.8 KB | 6.5 KB |
| Of that, .NET's own assemblies | 1.1 KB | 0.7 KB |
| Of that, the rest, such as dotnet.js | 0.1 KB | 0.1 KB |
| Each extra language of 100 texts | 3.7 KB | 1.8 KB |
| The approach as native code in dotnet.native.wasm, before compression | 76.2 KB | 215.2 KB |
| The approach as native code, compressed | 16.4 KB | 36.1 KB |
| Each extra language as native code, before compression | 0.0 KB | 8.5 KB |
| Each extra language as native code, compressed | 1.9 KB | 7.7 KB |

The files that grow by 0.5 KB or more, with 100 texts in the default language:

| File | resx and IStringLocalizer | Idioma |
|---|---:|---:|
| CodeChops.Idioma.wasm | 0.0 KB | 12.0 KB |
| Idioma.Benchmarks.Size.wasm | 3.8 KB | 6.5 KB |
| Microsoft.Extensions.Localization.Abstractions.wasm | 2.5 KB | 0.0 KB |
| Microsoft.Extensions.Localization.wasm | 8.0 KB | 0.0 KB |
| System.Collections.Immutable.wasm | -0.1 KB | 1.1 KB |
| System.Private.CoreLib.wasm | 0.3 KB | -2.3 KB |
| System.Threading.wasm | 0.0 KB | 1.7 KB |

Idioma in two languages, with the Dutch set in an assembly of its own that the app loads lazily, so only a Dutch user downloads it. Measured against the same app without localization:

| What's downloaded | Both sets in the app's assembly | The Dutch set loaded lazily |
|---|---:|---:|
| By a user of the default language | 21.1 KB | 36.0 KB |
| By a Dutch user | 21.1 KB | 40.9 KB |
| Of that, the Dutch set | 1.8 KB | 4.8 KB |
| By every user, as native code in dotnet.native.wasm, before compression | 223.7 KB | 480.9 KB |
