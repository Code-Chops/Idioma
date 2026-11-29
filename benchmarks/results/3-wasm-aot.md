Blazor WebAssembly, Mono AOT: .NET 11.0.0, in Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/158.0.0.0 Safari/537.36.

Showing one text, in nanoseconds, after the cost of the loop and the call is taken off:

| Text | Approach | en | nl | en-GB | de |
|---|---|---:|---:|---:|---:|
| Checkout | IStringLocalizer | 239 | 241 | 597 | 243 |
| Checkout | Idioma set | 17 | 17 | 17 | 17 |
| Checkout | Idioma inline | 21 | 21 | 21 | 21 |
| Checkout | Idioma attribute | 31 | 31 | 31 | 31 |
| Cart | IStringLocalizer | 239 | 242 | 245 | 239 |
| Cart | Idioma set | 18 | 18 | 20 | 20 |
| Cart | Idioma inline | 20 | 20 | 21 | 20 |
| Cart | Idioma attribute | 31 | 31 | 31 | 31 |
| Greeting(name) | IStringLocalizer | 344 | 346 | 713 | 345 |
| Greeting(name) | Idioma set | 50 | 51 | 51 | 50 |
| Greeting(name) | Idioma inline | 111 | 111 | 111 | 110 |

The loop and the call cost: en 8.8 ns, nl 8.7 ns, en-GB 8.8 ns, de 8.8 ns.
