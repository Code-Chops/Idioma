Blazor WebAssembly, Mono interpreter: .NET 11.0.0, in Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36.

Showing one text, in nanoseconds, after the cost of the loop and the call is taken off:

| Text | Approach | en | nl | en-GB | de |
|---|---|---:|---:|---:|---:|
| Checkout | IStringLocalizer | 946 | 1025 | 2700 | 956 |
| Checkout | Idioma set | 45 | 45 | 46 | 45 |
| Checkout | Idioma inline | 63 | 62 | 65 | 64 |
| Checkout | Idioma attribute | 124 | 117 | 115 | 126 |
| Cart | IStringLocalizer | 919 | 998 | 924 | 932 |
| Cart | Idioma set | 45 | 45 | 45 | 45 |
| Cart | Idioma inline | 64 | 62 | 65 | 65 |
| Cart | Idioma attribute | 124 | 116 | 115 | 126 |
| Greeting(name) | IStringLocalizer | 1491 | 1561 | 3340 | 1504 |
| Greeting(name) | Idioma set | 171 | 179 | 156 | 184 |
| Greeting(name) | Idioma inline | 403 | 406 | 392 | 439 |

The loop and the call cost: en 19.7 ns, nl 19.6 ns, en-GB 19.6 ns, de 19.8 ns.
