Blazor WebAssembly, Mono interpreter: .NET 11.0.0, in Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36.

Showing one text, in nanoseconds, after the cost of the loop and the call is taken off:

| Text | Approach | en | nl | en-GB | de |
|---|---|---:|---:|---:|---:|
| Checkout | IStringLocalizer | 711 | 736 | 2297 | 733 |
| Checkout | Idioma set | 42 | 41 | 88 | 38 |
| Checkout | Idioma inline | 59 | 56 | 58 | 58 |
| Checkout | Idioma attribute | 104 | 98 | 101 | 100 |
| Cart | IStringLocalizer | 700 | 756 | 700 | 717 |
| Cart | Idioma set | 45 | 42 | 41 | 38 |
| Cart | Idioma inline | 63 | 58 | 58 | 60 |
| Cart | Idioma attribute | 140 | 140 | 100 | 99 |
| Greeting(name) | IStringLocalizer | 1179 | 1173 | 2672 | 1177 |
| Greeting(name) | Idioma set | 138 | 137 | 141 | 156 |
| Greeting(name) | Idioma inline | 336 | 328 | 332 | 363 |

The loop and the call cost: en 13.2 ns, nl 13.2 ns, en-GB 13.9 ns, de 13.5 ns.
