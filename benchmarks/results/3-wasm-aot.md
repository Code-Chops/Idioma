Blazor WebAssembly, Mono AOT: .NET 11.0.0, in Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36.

Showing one text, in nanoseconds, after the cost of the loop and the call is taken off:

| Text | Approach | en | nl | en-GB | de |
|---|---|---:|---:|---:|---:|
| Checkout | IStringLocalizer | 217 | 187 | 524 | 192 |
| Checkout | Idioma set | 15 | 15 | 16 | 15 |
| Checkout | Idioma inline | 18 | 19 | 19 | 19 |
| Checkout | Idioma attribute | 28 | 27 | 29 | 28 |
| Cart | IStringLocalizer | 183 | 211 | 186 | 188 |
| Cart | Idioma set | 15 | 22 | 16 | 15 |
| Cart | Idioma inline | 18 | 19 | 19 | 18 |
| Cart | Idioma attribute | 34 | 29 | 28 | 28 |
| Greeting(name) | IStringLocalizer | 313 | 316 | 665 | 331 |
| Greeting(name) | Idioma set | 42 | 41 | 42 | 42 |
| Greeting(name) | Idioma inline | 93 | 93 | 94 | 93 |

The loop and the call cost: en 7.8 ns, nl 7.5 ns, en-GB 7.5 ns, de 7.5 ns.
